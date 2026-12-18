#!/usr/bin/env bash
# subspace.sh
#
# Subspace: a comfortable Debian desktop inside systemd-nspawn.
#
# Builds (or repairs) or removes a Debian (trixie) systemd-nspawn container wired
# to the host user's Wayland/X11, D-Bus, PipeWire/PulseAudio, Fcitx5 and GPU (/dev/dri).
#
#   sudo bash subspace.sh --setup     build or repair the container
#   sudo bash subspace.sh --remove    remove the container and all host-side state
#
# Design notes
#   * The container account mirrors the host account: name, UID, primary GID and
#     password hash (re-run --setup to re-sync a changed host password).
#   * PrivateUsers=no is intentional: the container user shares the host UID so
#     sockets and device nodes work as-is. The container is NOT a security boundary.
#   * The container shares the host network namespace, so systemd-networkd/-resolved
#     are masked inside it to never interfere with the host's interfaces or DNS.
#   * Only /dev/dri is passed through. NVIDIA's proprietary stack is not handled.
#   * systemd linger is enabled for the user so /run/user/UID exists before startup.
#     --remove disables it again only if this script enabled it and no other
#     Subspace-managed container still binds that runtime directory.
set -Eeuo pipefail
umask 022

readonly APP_NAME=subspace
readonly APP_TITLE=Subspace
readonly MACHINE_NAME=subspace
readonly DEBIAN_RELEASE=trixie
readonly DEBIAN_MIRROR=https://deb.debian.org/debian/
readonly DEBIAN_SECURITY_MIRROR=https://deb.debian.org/debian-security/
readonly HOST_RUNTIME_MOUNT=/run/host-user

readonly MACHINES_DIR=/var/lib/machines
readonly STATE_BASE_DIR=/var/lib/$APP_NAME
readonly MANAGED_MARKER="# Managed by $APP_TITLE."

readonly CORE_PACKAGES=(
    systemd systemd-sysv dbus sudo locales ca-certificates passwd
    libnss-systemd libpam-systemd libnss-myhostname
)
readonly DESKTOP_PACKAGES=(
    fonts-noto-cjk xdg-user-dirs xdg-utils desktop-file-utils
    fcitx5-frontend-all gsettings-desktop-schemas gnome-themes-extra-data
    adwaita-icon-theme adwaita-icon-theme-legacy
    qt5-gtk-platformtheme qt6-gtk-platformtheme qtwayland5 qt6-wayland
    libwayland-client0 libwayland-cursor0 libwayland-egl1 libxkbcommon0
    libx11-6 libx11-xcb1 libxcb1
    libgl1 libegl1 libglx0 libgl1-mesa-dri mesa-vulkan-drivers libvulkan1
    libpulse0 'libpipewire-0.3-0t64|libpipewire-0.3-0' pipewire-alsa libasound2-plugins
)
readonly MASKED_UNITS=(
    systemd-networkd.service systemd-networkd.socket
    systemd-networkd-wait-online.service systemd-resolved.service
)

COMMAND=''
DEBIAN_ARCH=''
TARGET_USER=''
TARGET_UID=''
TARGET_GID=''
TARGET_GROUP=''
TARGET_HOME=''
HOST_RUNTIME_DIR=''
CONTAINER_UID=''
CONTAINER_GID=''
CONTAINER_HOME=''
HOST_FONT_DIR=''
DRM=0
WANT_XAUTH=0
WANT_FONTS=0

MACHINE_ROOT=''
STATE_DIR=''
POLICY_MARKER=''
POLICY_BACKUP=''
POLICY_PATH=''
NSPAWN_CONFIG=''
SERVICE=''
SERVICE_DROPIN_DIR=''
DROPIN_PATH=''
HOST_ENV_SCRIPT_PATH=''
LOCK_FILE=''

SETUP_STARTED=0
SETUP_OK=0
FRESH=0
STAGING_ROOT=''
POLICY_STATE_DIR=''
ACTIVE_TEMP_FILE=''

OUT_GREEN='' OUT_RESET='' ERR_YELLOW='' ERR_RED='' ERR_RESET=''
if [[ -z ${NO_COLOR:-} ]]; then
    if [[ -t 1 ]]; then
        OUT_GREEN=$'\e[1;32m' OUT_RESET=$'\e[0m'
    fi
    if [[ -t 2 ]]; then
        ERR_YELLOW=$'\e[1;33m' ERR_RED=$'\e[1;31m' ERR_RESET=$'\e[0m'
    fi
fi

log_info() { printf '%s[INFO]%s %s\n' "$OUT_GREEN" "$OUT_RESET" "$*"; }
log_warn() { printf '%s[WARN]%s %s\n' "$ERR_YELLOW" "$ERR_RESET" "$*" >&2; }
die()      { printf '%s[ERROR]%s %s\n' "$ERR_RED" "$ERR_RESET" "$*" >&2; exit 1; }

# --- In-container POSIX sh scripts ----------------------------------------------

IFS= read -r -d '' RESOLVE_PACKAGES_SCRIPT <<'EOF' || true
for spec in "$@"; do
    chosen=''
    IFS='|'
    for cand in $spec; do
        version=$(LC_ALL=C apt-cache policy "$cand" 2>/dev/null | sed -n 's/^  Candidate: //p')
        if [ -n "$version" ] && [ "$version" != '(none)' ]; then
            chosen=$cand
            break
        fi
    done
    unset IFS
    if [ -n "$chosen" ]; then
        printf '+%s\n' "$chosen"
    else
        printf -- '-%s\n' "$spec"
    fi
done
EOF
readonly RESOLVE_PACKAGES_SCRIPT

IFS= read -r -d '' CONTAINER_ACCOUNT_SCRIPT <<'EOF' || true
user=$1 uid=$2 gid=$3 home=$4; shift 4
grp=sudo
getent group sudo >/dev/null || groupadd sudo
for g in "$@"; do
    [ "$g" -ne 0 ] || continue
    n=$(getent group "$g" | cut -d: -f1 || true)
    if [ -z "$n" ]; then
        n=hostgid$g
        if getent group "$n" >/dev/null 2>&1; then
            n=hostgid_${g}_$$
        fi
        groupadd --gid "$g" "$n"
    fi
    grp=$grp,$n
done
usermod --append --groups "$grp" "$user"
[ -d "$home" ] || install -d -o "$uid" -g "$gid" -m 0755 "$home"
for d in \
    "$home" \
    "$home/.config" \
    "$home/.config/glib-2.0" \
    "$home/.config/glib-2.0/settings" \
    "$home/.config/gtk-3.0" \
    "$home/.config/gtk-4.0" \
    "$home/.local" \
    "$home/.local/share" \
    "$home/.local/share/fonts"
do
    if [ -d "$d" ] && [ ! -L "$d" ] && [ "$(stat -c %u "$d")" = 0 ]; then
        chown "$uid:$gid" "$d" && echo "Fixed root-owned directory: $d"
    fi
done
EOF
readonly CONTAINER_ACCOUNT_SCRIPT

IFS= read -r -d '' CONTAINER_USER_SETUP_SCRIPT <<'EOF' || true
cd "$1"
_cleanup_tmp=''
trap '[ -z "$_cleanup_tmp" ] || rm -f "$_cleanup_tmp"' EXIT

mkdir -p .local/share
[ -d .config ] || mkdir -m 0700 .config
[ -d .config/glib-2.0/settings ] || mkdir -p -m 0700 .config/glib-2.0/settings
if [ "$3" = 1 ]; then mkdir -p .local/share/fonts; fi
if [ "$2" = 1 ] && [ ! -e .Xauthority ] && [ ! -L .Xauthority ]; then
    install -m 0600 /dev/null .Xauthority
fi

backup_once() {
    target=$1 tag=$2
    [ -f "$target" ] || return 0
    [ -e "$target.before-subspace-$tag" ] && return 0
    cp -p "$target" "$target.before-subspace-$tag"
}

set_ini_key() {
    file=$1 key=$2 value=$3
    mkdir -p "$(dirname "$file")"
    resolved=$(readlink -f "$file")
    mkdir -p "$(dirname "$resolved")"
    [ ! -e "$resolved" ] || [ -f "$resolved" ] || { echo "Not a regular settings file: $resolved" >&2; return 1; }
    _cleanup_tmp=$(mktemp "$resolved.XXXXXX")
    if [ -f "$resolved" ]; then
        mode=$(stat -c %a "$resolved")
        awk -v key="$key" -v value="$value" '
            function emit() { if (!seen) { print key "=" value; seen=1 } }
            function is_key_line(s,    p, k) {
                p = index(s, "=")
                if (!p) return 0
                k = substr(s, 1, p - 1)
                gsub(/^[[:space:]]+|[[:space:]]+$/, "", k)
                return (k == key)
            }
            /^\[[^]]+\][[:space:]]*$/ {
                if (in_settings) emit()
                in_settings = ($0 == "[Settings]")
                if (in_settings) found_settings = 1
                print
                next
            }
            in_settings && is_key_line($0) {
                if (!seen) print key "=" value
                seen=1
                next
            }
            { print }
            END {
                if (in_settings) emit()
                if (!found_settings) {
                    if (NR) print ""
                    print "[Settings]"
                    print key "=" value
                }
            }
        ' "$resolved" > "$_cleanup_tmp"
        [ "$mode" ] || mode=0644
    else
        mode=0644
        printf '[Settings]\n%s=%s\n' "$key" "$value" > "$_cleanup_tmp"
    fi
    if [ -f "$resolved" ] && cmp -s "$_cleanup_tmp" "$resolved"; then
        rm -f "$_cleanup_tmp"
        _cleanup_tmp=''
        return 0
    fi
    backup_once "$resolved" fcitx
    chmod "$mode" "$_cleanup_tmp"
    mv -f "$_cleanup_tmp" "$resolved"
    _cleanup_tmp=''
}

set_gtk2_im() {
    file=$(readlink -f .gtkrc-2.0)
    mkdir -p "$(dirname "$file")"
    _cleanup_tmp=$(mktemp "$file.XXXXXX")
    if [ -f "$file" ]; then
        mode=$(stat -c %a "$file")
        awk '
            /^[[:space:]]*gtk-im-module[[:space:]]*=/ {
                if (!seen) print "gtk-im-module=\"fcitx\""
                seen=1
                next
            }
            { print }
            END { if (!seen) print "gtk-im-module=\"fcitx\"" }
        ' "$file" > "$_cleanup_tmp"
        if cmp -s "$_cleanup_tmp" "$file"; then
            rm -f "$_cleanup_tmp"
            _cleanup_tmp=''
            return 0
        fi
        backup_once "$file" fcitx
    else
        mode=0644
        printf 'gtk-im-module="fcitx"\n' > "$_cleanup_tmp"
    fi
    chmod "$mode" "$_cleanup_tmp"
    mv -f "$_cleanup_tmp" "$file"
    _cleanup_tmp=''
}

set_gtk2_im
set_ini_key .config/gtk-3.0/settings.ini gtk-im-module fcitx
set_ini_key .config/gtk-4.0/settings.ini gtk-im-module fcitx

keyfile=$(readlink -f .config/glib-2.0/settings/keyfile)
_cleanup_tmp=$(mktemp "$keyfile.XXXXXX")
if [ -f "$keyfile" ]; then
    mode=$(stat -c %a "$keyfile")
    awk '
        function emit_missing() {
            if (!have_color_scheme) print "color-scheme=\047prefer-dark\047"
            if (!have_gtk_theme) print "gtk-theme=\047Adwaita-dark\047"
        }
        /^\[[^]]+\][[:space:]]*$/ {
            if (in_target) emit_missing()
            in_target = ($0 == "[org/gnome/desktop/interface]")
            if (in_target) found_target = 1
            print
            next
        }
        in_target && /^[[:space:]]*color-scheme[[:space:]]*=/ {
            if (!have_color_scheme) print "color-scheme=\047prefer-dark\047"
            have_color_scheme = 1
            next
        }
        in_target && /^[[:space:]]*gtk-theme[[:space:]]*=/ {
            if (!have_gtk_theme) print "gtk-theme=\047Adwaita-dark\047"
            have_gtk_theme = 1
            next
        }
        { print }
        END {
            if (in_target) emit_missing()
            if (!found_target) {
                print ""
                print "[org/gnome/desktop/interface]"
                print "color-scheme=\047prefer-dark\047"
                print "gtk-theme=\047Adwaita-dark\047"
            }
        }
    ' "$keyfile" > "$_cleanup_tmp"
    [ "$mode" ] || mode=0644
else
    mode=0644
    printf "[org/gnome/desktop/interface]\ncolor-scheme='prefer-dark'\ngtk-theme='Adwaita-dark'\n" > "$_cleanup_tmp"
fi
if ! cmp -s "$_cleanup_tmp" "$keyfile"; then
    backup_once "$keyfile" dark-mode
    chmod "$mode" "$_cleanup_tmp"
    mv -f "$_cleanup_tmp" "$keyfile"
else
    rm -f "$_cleanup_tmp"
fi
_cleanup_tmp=''

[ -e .bashrc ] || : > .bashrc
for rc in .profile .bashrc; do
    [ -f "$rc" ] || continue
    if ! grep -Fq 90-subspace.sh "$rc"; then
        printf '\nif [ -r /etc/profile.d/90-subspace.sh ]; then\n    . /etc/profile.d/90-subspace.sh\nfi\n' >> "$rc"
    fi
done
EOF
readonly CONTAINER_USER_SETUP_SCRIPT

IFS= read -r -d '' HOST_ENV_SCRIPT_BODY <<'EOF_HOST_ENV' || true
    export SUBSPACE_ENV_LOADED SUBSPACE_MACHINE

    _rt=$_subspace_rt
    _uid="${_subspace_uid:-$(id -u)}"

    if [ -d "$_rt" ] && [ "$(stat -c '%u' "$_rt" 2>/dev/null)" = "$(id -u)" ]; then
        export XDG_RUNTIME_DIR="$_rt"

        if [ -S "$_rt/bus" ]; then
            export DBUS_SESSION_BUS_ADDRESS="unix:path=$_rt/bus"
            _env=$(systemctl --user show-environment 2>/dev/null || true)
            while IFS= read -r _line; do
                case "$_line" in
                    DISPLAY=*|WAYLAND_DISPLAY=*|XAUTHORITY=*|XDG_SESSION_TYPE=*|XDG_CURRENT_DESKTOP=*|XDG_SESSION_DESKTOP=*|DESKTOP_SESSION=*|GDK_BACKEND=*|QT_QPA_PLATFORM=*)
                        export "$_line"
                        ;;
                esac
            done <<EOF_ENV
$_env
EOF_ENV
        else
            unset DBUS_SESSION_BUS_ADDRESS
        fi

        case "${WAYLAND_DISPLAY:-}" in
            "/run/user/$_uid/"*)
                WAYLAND_DISPLAY="$_rt/${WAYLAND_DISPLAY#"/run/user/$_uid/"}"
                export WAYLAND_DISPLAY
                ;;
        esac

        if [ -n "${WAYLAND_DISPLAY:-}" ]; then
            case "$WAYLAND_DISPLAY" in
                /*) _sock="$WAYLAND_DISPLAY" ;;
                *)  _sock="$_rt/$WAYLAND_DISPLAY" ;;
            esac
            [ -S "$_sock" ] || unset WAYLAND_DISPLAY
        fi
        if [ -z "${WAYLAND_DISPLAY:-}" ]; then
            for _sock in "$_rt"/wayland-*; do
                [ -S "$_sock" ] || continue
                WAYLAND_DISPLAY="${_sock##*/}"
                export WAYLAND_DISPLAY
                break
            done
        fi

        case "${XAUTHORITY:-}" in
            "/run/user/$_uid/"*)
                XAUTHORITY="$_rt/${XAUTHORITY#"/run/user/$_uid/"}"
                export XAUTHORITY
                ;;
            "${_subspace_host_home}/.Xauthority")
                XAUTHORITY="${_subspace_cont_home}/.Xauthority"
                export XAUTHORITY
                ;;
        esac

        case "${DISPLAY:-}" in
            :[0-9]*|unix:[0-9]*)
                _num="${DISPLAY#*:}"
                _num="${_num%%.*}"
                [ -S "/tmp/.X11-unix/X$_num" ] || unset DISPLAY
                ;;
        esac
        if [ -z "${DISPLAY:-}" ]; then
            for _sock in /tmp/.X11-unix/X*; do
                [ -S "$_sock" ] || continue
                DISPLAY=":${_sock##*/X}"
                export DISPLAY
                break
            done
        fi

        if [ -z "${XAUTHORITY:-}" ] || [ ! -r "$XAUTHORITY" ]; then
            unset XAUTHORITY
            if [ -r "${_subspace_cont_home}/.Xauthority" ]; then
                XAUTHORITY="${_subspace_cont_home}/.Xauthority"
                export XAUTHORITY
            else
                for _auth in "$_rt"/.mutter-Xwaylandauth.* "$_rt"/xauth_* "$_rt"/Xauthority; do
                    [ -r "$_auth" ] || continue
                    XAUTHORITY="$_auth"
                    export XAUTHORITY
                    break
                done
            fi
        fi

        if [ -S "$_rt/pulse/native" ]; then
            PULSE_SERVER="unix:$_rt/pulse/native"
            export PULSE_SERVER
        fi
    fi

    unset GTK_IM_MODULE
    export QT_IM_MODULE=fcitx SDL_IM_MODULE=fcitx
    export QT_IM_MODULES='wayland;fcitx;ibus'
    export XMODIFIERS='@im=fcitx'

    export GTK_THEME='Adwaita:dark'
    export QT_QPA_PLATFORMTHEME=gtk3
    export GSETTINGS_BACKEND=keyfile
    export ADW_DISABLE_PORTAL=1

    unset _subspace_rt _subspace_uid _subspace_host_home _subspace_cont_home \
        _rt _uid _env _line _sock _auth _num
fi
EOF_HOST_ENV
readonly HOST_ENV_SCRIPT_BODY

# --- CLI & validation -----------------------------------------------------------

usage() {
    cat <<EOF
$APP_TITLE: a comfortable Debian ($DEBIAN_RELEASE) desktop in systemd-nspawn.

Usage: sudo bash ${0##*/} <--setup | --remove>

Options:
  --setup     Build or repair the '$MACHINE_NAME' container
  --remove    Remove the container completely (rootfs, configuration, state,
              and linger if enabled by $APP_TITLE)
EOF
}

parse_args() {
    if (( $# == 0 )); then
        usage >&2
        exit 1
    fi
    if (( $# > 1 )); then
        die "Specify exactly one option: --setup or --remove."
    fi
    case $1 in
        --setup)   COMMAND=setup ;;
        --remove)  COMMAND=remove ;;
        -h|--help) usage; exit 0 ;;
        *)         die "Unknown option: $1 (expected --setup or --remove)" ;;
    esac
}

# --- Error handling & cleanup ---------------------------------------------------

on_error() {
    local status=$?
    trap - ERR
    printf '%s[ERROR]%s Command failed (status %s): %s\n' \
        "$ERR_RED" "$ERR_RESET" "$status" "$BASH_COMMAND" >&2
    exit "$status"
}

cleanup() {
    local status=$?
    trap - EXIT ERR INT TERM HUP
    set +e
    if [[ -n $POLICY_STATE_DIR ]]; then
        if ! restore_policy; then
            log_warn "IMPORTANT: policy-rc.d restoration is pending. Recovery journal: $POLICY_STATE_DIR"
            (( status != 0 )) || status=1
        fi
    fi
    if [[ -n $STAGING_ROOT && -d $STAGING_ROOT ]]; then
        rm -rf --one-file-system -- "$STAGING_ROOT"
    fi
    if [[ -n $ACTIVE_TEMP_FILE ]]; then
        rm -f -- "$ACTIVE_TEMP_FILE"
        ACTIVE_TEMP_FILE=''
    fi
    if (( SETUP_STARTED && ! SETUP_OK )); then
        log_warn "Setup did not complete; $SERVICE may have been left stopped. Fix the problem and re-run."
    fi
    exit "$status"
}

# --- Helpers --------------------------------------------------------------------

is_managed_header() {
    [[ $1 == "$MANAGED_MARKER"* ]]
}

write_file() {
    local dest=$1 mode=$2 content=$3 tmp
    mkdir -p -- "$(dirname -- "$dest")"
    tmp=$(mktemp "$dest.XXXXXX")
    ACTIVE_TEMP_FILE=$tmp
    printf '%s\n' "$content" > "$tmp"
    chmod "$mode" "$tmp"
    mv -fT -- "$tmp" "$dest"
    ACTIVE_TEMP_FILE=''
}

systemd_quote() {
    local v=${1//\\/\\\\}
    v=${v//%/%%}
    printf '"%s"' "${v//\"/\\\"}"
}

sh_quote() {
    local v=${1//\'/\'\\\'\'}
    printf "'%s'" "$v"
}

backup_unmanaged_file() {
    local path=$1 backup first_line
    [[ -e $path || -L $path ]] || return 0
    if [[ -f $path && ! -L $path ]]; then
        first_line=$(head -n 1 -- "$path")
        if is_managed_header "$first_line"; then
            return 0
        fi
    fi
    backup="$path.backup.$(date +%Y%m%d%H%M%S).$$"
    cp -a -- "$path" "$backup"
    log_warn "Preserved existing unmanaged file as $backup"
}

claim_machine() {
    mkdir -p -- "$STATE_DIR"
    chmod 0700 "$STATE_DIR"
}

remove_if_managed() {
    local path=$1
    [[ -e $path || -L $path ]] || return 0
    if [[ -f $path && ! -L $path ]] && is_managed_header "$(head -n 1 -- "$path")"; then
        rm -f -- "$path"
        log_info "Removed $path"
    else
        log_warn "Left $path in place (not managed by $APP_TITLE)."
    fi
}

confirm() {
    local reply
    [[ -t 0 && -t 1 ]] || return 1
    read -r -p "$1 [y/N] " reply || return 1
    [[ $reply == [yY] || $reply == [yY][eE][sS] ]]
}

need_cmds() {
    local cmd
    for cmd in "$@"; do
        command -v "$cmd" >/dev/null || die "Required command is missing: $cmd"
    done
}

require_root() {
    (( EUID == 0 )) || die "Run this script via sudo from a normal user account."
}

init_paths() {
    MACHINE_ROOT=$MACHINES_DIR/$MACHINE_NAME
    STATE_DIR=$STATE_BASE_DIR/$MACHINE_NAME
    POLICY_MARKER=$STATE_DIR/policy-rc.d/pending
    POLICY_BACKUP=$STATE_DIR/policy-rc.d/original
    POLICY_PATH=$MACHINE_ROOT/usr/sbin/policy-rc.d
    NSPAWN_CONFIG=/etc/systemd/nspawn/$MACHINE_NAME.nspawn
    SERVICE=systemd-nspawn@$MACHINE_NAME.service
    SERVICE_DROPIN_DIR=/etc/systemd/system/$SERVICE.d
    DROPIN_PATH=$SERVICE_DROPIN_DIR/90-subspace.conf
    HOST_ENV_SCRIPT_PATH=$MACHINE_ROOT/etc/profile.d/90-subspace.sh
}

acquire_lock() {
    local dir=/run/lock
    [[ -d $dir ]] || dir=/run
    LOCK_FILE=$dir/$APP_NAME-$MACHINE_NAME.lock
    exec 9>"$LOCK_FILE"
    flock -n 9 || die "Another $APP_TITLE process for '$MACHINE_NAME' is already running."
}

load_target_user() {
    local re='^[a-zA-Z_][a-zA-Z0-9_.-]*\$?$'
    TARGET_USER=${SUDO_USER:-${DOAS_USER:-}}
    if [[ -z $TARGET_USER && -n ${PKEXEC_UID:-} ]]; then
        TARGET_USER=$(getent passwd "$PKEXEC_UID" | cut -d: -f1 || true)
    fi
    [[ -n $TARGET_USER && $TARGET_USER != root ]] || \
        die "No non-root host user detected (run this script via sudo from a normal user account)."
    [[ $TARGET_USER =~ $re ]] || die "Invalid host username: '$TARGET_USER'"
    TARGET_UID=$(id -u -- "$TARGET_USER") || die "Host user '$TARGET_USER' does not exist."
    TARGET_GID=$(id -g -- "$TARGET_USER")
    TARGET_GROUP=$(id -gn -- "$TARGET_USER")
    (( TARGET_UID != 0 )) || die "Target user must not have UID 0."
    TARGET_HOME=$(getent passwd "$TARGET_USER" | cut -d: -f6) || die "Cannot resolve host user '$TARGET_USER'."
    [[ $TARGET_HOME == /* && -d $TARGET_HOME ]] || die "Invalid host home directory: '${TARGET_HOME}'"
    HOST_RUNTIME_DIR=/run/user/$TARGET_UID
}

resolve_arch() {
    case "$(uname -m)" in
        x86_64)  DEBIAN_ARCH=amd64 ;;
        aarch64) DEBIAN_ARCH=arm64 ;;
        *)       die "Unsupported host architecture: $(uname -m)" ;;
    esac
}

# --- Container execution --------------------------------------------------------

nspawn_run() {
    systemd-nspawn --quiet --console=pipe --directory="$MACHINE_ROOT" \
        --as-pid2 --register=no --settings=no \
        --setenv=DEBIAN_FRONTEND=noninteractive "$@" </dev/null
}

nspawn_pipe() {
    systemd-nspawn --quiet --console=pipe --directory="$MACHINE_ROOT" \
        --as-pid2 --register=no --settings=no \
        --setenv=DEBIAN_FRONTEND=noninteractive "$@"
}

nspawn_tty() {
    systemd-nspawn --quiet --console=interactive --directory="$MACHINE_ROOT" \
        --as-pid2 --register=no --settings=no \
        --setenv=DEBIAN_FRONTEND=noninteractive "$@"
}

# --- policy-rc.d transaction ----------------------------------------------------

restore_policy() {
    [[ -n $POLICY_MARKER && -f $POLICY_MARKER ]] || return 0

    local state tmpdir
    state=$(<"$POLICY_MARKER") || return 1
    case "$state" in
        preparing-present|preparing-absent)
            rm -f -- "$POLICY_MARKER" "$POLICY_BACKUP" || return 1
            return 0
            ;;
        present)
            if [[ ! -e $POLICY_BACKUP && ! -L $POLICY_BACKUP ]]; then
                log_warn "Cannot restore policy-rc.d: backup is missing ($POLICY_BACKUP)."
                return 1
            fi
            mkdir -p -- "$MACHINE_ROOT/usr/sbin" || return 1
            tmpdir=$(mktemp -d "$MACHINE_ROOT/usr/sbin/.policy-restore.XXXXXX") || return 1
            if ! cp -a -- "$POLICY_BACKUP" "$tmpdir/policy-rc.d"; then
                rmdir -- "$tmpdir" 2>/dev/null || true
                return 1
            fi
            if ! mv -fT -- "$tmpdir/policy-rc.d" "$POLICY_PATH"; then
                rm -f -- "$tmpdir/policy-rc.d" 2>/dev/null || true
                rmdir -- "$tmpdir" 2>/dev/null || true
                return 1
            fi
            rmdir -- "$tmpdir" || return 1
            [[ -e $POLICY_PATH || -L $POLICY_PATH ]] || return 1
            ;;
        absent)
            rm -f -- "$POLICY_PATH" || return 1
            [[ ! -e $POLICY_PATH && ! -L $POLICY_PATH ]] || return 1
            ;;
        *)
            log_warn "Invalid policy-rc.d recovery marker: $POLICY_MARKER"
            return 1
            ;;
    esac

    rm -f -- "$POLICY_MARKER" || return 1
    rm -f -- "$POLICY_BACKUP" || log_warn "Restored policy-rc.d, but could not remove backup: $POLICY_BACKUP"
    log_info "Restored the original policy-rc.d state."
}

prepare_policy() {
    local state tmpdir

    POLICY_STATE_DIR=$STATE_DIR/policy-rc.d
    mkdir -p -- "$POLICY_STATE_DIR" "$MACHINE_ROOT/usr/sbin"
    chmod 0700 "$POLICY_STATE_DIR"

    restore_policy || die "Could not recover a previous policy-rc.d transaction; refusing to continue."
    rm -f -- "$POLICY_BACKUP"

    if [[ -e $POLICY_PATH || -L $POLICY_PATH ]]; then
        [[ ! -d $POLICY_PATH || -L $POLICY_PATH ]] || die "Unexpected directory at $POLICY_PATH"
        write_file "$POLICY_MARKER" 0600 preparing-present
        tmpdir=$(mktemp -d "$POLICY_STATE_DIR/.backup.XXXXXX")
        cp -a -- "$POLICY_PATH" "$tmpdir/original"
        mv -fT -- "$tmpdir/original" "$POLICY_BACKUP"
        rmdir -- "$tmpdir"
        state=present
    else
        write_file "$POLICY_MARKER" 0600 preparing-absent
        state=absent
    fi

    write_file "$POLICY_MARKER" 0600 "$state"
    write_file "$POLICY_PATH" 0755 '#!/bin/sh
exit 101'
}

# --- APT source detection -------------------------------------------------------

apt_suite_present() {
    local suite=$1 exclude_file=${2:-} file
    local -a files=()
    [[ -f $MACHINE_ROOT/etc/apt/sources.list ]] && files+=("$MACHINE_ROOT/etc/apt/sources.list")
    for file in "$MACHINE_ROOT"/etc/apt/sources.list.d/*.list "$MACHINE_ROOT"/etc/apt/sources.list.d/*.sources; do
        [[ -f $file && ( -z $exclude_file || $file != "$exclude_file" ) ]] && files+=("$file")
    done
    (( ${#files[@]} )) || return 1

    LC_ALL=C awk -v suite="$suite" '
        BEGIN { enabled = 1 }
        function has_token(value, token, n, parts, i) {
            n = split(value, parts, /[[:space:]]+/)
            for (i = 1; i <= n; i++) if (parts[i] == token) return 1
            return 0
        }
        function flush() {
            if (enabled && has_binary && found) matched = 1
            enabled = 1; has_binary = 0; found = 0; field = ""
        }
        FNR == 1 { if (NR > 1) flush() }
        /^[[:space:]]*#/ { next }
        FILENAME ~ /\.sources$/ {
            if ($0 ~ /^[[:space:]]*$/) { flush(); next }
            if ($0 ~ /^[[:space:]]/) {
                value = $0
                sub(/^[[:space:]]+/, "", value)
                if (field == "types" && has_token(value, "deb")) has_binary = 1
                if (field == "suites" && has_token(value, suite)) found = 1
                next
            }
            colon = index($0, ":")
            if (!colon) { field = ""; next }
            field = tolower(substr($0, 1, colon - 1))
            value = substr($0, colon + 1)
            sub(/^[[:space:]]+/, "", value)
            if (field == "enabled" && tolower(value) ~ /^(no|false|0)[[:space:]]*$/) enabled = 0
            if (field == "types" && has_token(value, "deb")) has_binary = 1
            if (field == "suites" && has_token(value, suite)) found = 1
            next
        }
        $1 == "deb" {
            suite_field = 3
            if ($2 ~ /^\[/) {
                for (i = 2; i <= NF; i++) if ($i ~ /\]$/) { suite_field = i + 2; break }
            }
            if ($suite_field == suite) matched = 1
        }
        END { flush(); exit !matched }
    ' "${files[@]}"
}

# --- setup stages ---------------------------------------------------------------

stop_container() {
    if systemctl is-active --quiet "$SERVICE"; then
        if [[ -t 0 && -t 1 ]]; then
            confirm "$SERVICE is running. It will be stopped and restarted; open applications inside it will be closed. Continue?" || \
                die "Aborted."
        else
            log_warn "$SERVICE is running; it will be stopped and restarted."
        fi
    fi
    SETUP_STARTED=1
    log_info "Stopping $SERVICE..."
    systemctl stop "$SERVICE"
    systemctl reset-failed "$SERVICE" 2>/dev/null || true
}

setup_rootfs() {
    local rootfs_id rootfs_codename rootfs_arch

    [[ ! -L $MACHINE_ROOT ]] || die "Refusing to use a symlink as the container root: $MACHINE_ROOT"
    mkdir -p -- "$(dirname -- "$MACHINE_ROOT")"

    if [[ -f $MACHINE_ROOT/etc/debian_version && -f $MACHINE_ROOT/etc/os-release ]]; then
        log_info "Existing rootfs found; validating Debian release and architecture."
    else
        command -v debootstrap >/dev/null || die "Required command is missing: debootstrap"
        compgen -G '/usr/share/keyrings/debian-archive-keyring.*' >/dev/null || \
            log_warn "debian-archive-keyring was not found on the host; debootstrap may fail with a signature error."
        if [[ -e $MACHINE_ROOT ]]; then
            [[ -d $MACHINE_ROOT ]] || die "Container path exists and is not a directory: $MACHINE_ROOT"
            [[ -z $(find "$MACHINE_ROOT" -mindepth 1 -maxdepth 1 -print -quit) ]] || \
                die "The rootfs is non-empty but incomplete. Inspect $MACHINE_ROOT and remove it manually before retrying."
            rmdir -- "$MACHINE_ROOT"
        fi
        log_info "Creating Debian $DEBIAN_RELEASE ($DEBIAN_ARCH) rootfs..."
        STAGING_ROOT=$(mktemp -d "$(dirname -- "$MACHINE_ROOT")/.${MACHINE_NAME}.staging.XXXXXX")
        debootstrap --arch="$DEBIAN_ARCH" --variant=minbase --include=ca-certificates \
            "$DEBIAN_RELEASE" "$STAGING_ROOT" "$DEBIAN_MIRROR"
        chmod 0755 "$STAGING_ROOT"
        mv -T -- "$STAGING_ROOT" "$MACHINE_ROOT"
        STAGING_ROOT=''
        FRESH=1
    fi
    [[ -f $MACHINE_ROOT/etc/os-release && -f $MACHINE_ROOT/etc/debian_version ]] || die "The Debian rootfs is incomplete."

    rootfs_id=$(awk -F= '$1 == "ID" { gsub(/^"|"$/, "", $2); print $2; exit }' "$MACHINE_ROOT/etc/os-release")
    rootfs_codename=$(awk -F= '$1 == "VERSION_CODENAME" { gsub(/^"|"$/, "", $2); print $2; exit }' "$MACHINE_ROOT/etc/os-release")
    [[ $rootfs_id == debian ]] || die "Expected Debian rootfs, found ID='${rootfs_id:-unknown}'."
    [[ $rootfs_codename == "$DEBIAN_RELEASE" ]] || \
        die "Expected Debian $DEBIAN_RELEASE, found VERSION_CODENAME='${rootfs_codename:-unknown}'. Refusing to mix releases."
    rootfs_arch=$(chroot "$MACHINE_ROOT" /usr/bin/dpkg --print-architecture | tr -d '[:space:]') || \
        die "Cannot determine the rootfs architecture."
    [[ $rootfs_arch == "$DEBIAN_ARCH" ]] || \
        die "Expected rootfs architecture $DEBIAN_ARCH, found $(printf '%q' "$rootfs_arch")."
    claim_machine
}

setup_apt_sources() {
    local sources_dir=$MACHINE_ROOT/etc/apt/sources.list.d
    local supplemental=$sources_dir/$APP_NAME.sources
    local extra='' stanza
    mkdir -p -- "$sources_dir"

    if ! apt_suite_present "$DEBIAN_RELEASE-security" "$supplemental"; then
        printf -v stanza 'Types: deb\nURIs: %s\nSuites: %s-security\nComponents: main' \
            "$DEBIAN_SECURITY_MIRROR" "$DEBIAN_RELEASE"
        extra+="$stanza"$'\n\n'
    fi
    if ! apt_suite_present "$DEBIAN_RELEASE-updates" "$supplemental"; then
        printf -v stanza 'Types: deb\nURIs: %s\nSuites: %s-updates\nComponents: main' \
            "$DEBIAN_MIRROR" "$DEBIAN_RELEASE"
        extra+="$stanza"$'\n\n'
    fi

    if [[ -n $extra ]]; then
        backup_unmanaged_file "$supplemental"
        write_file "$supplemental" 0644 "${MANAGED_MARKER}"$'\n'"${extra%$'\n'}"
        log_info "Added missing Debian security/updates APT sources."
    elif [[ -f $supplemental && ! -L $supplemental ]] && \
         is_managed_header "$(head -n 1 -- "$supplemental")"; then
        rm -f -- "$supplemental"
        log_info "Removed redundant generated Debian APT sources."
    fi
}

setup_packages() {
    local resolved line
    local -a install=("${CORE_PACKAGES[@]}") skipped=()

    prepare_policy
    setup_apt_sources

    log_info "Installing packages..."
    nspawn_run dpkg --configure -a
    nspawn_run apt-get -o Acquire::Retries=3 update
    if (( FRESH )); then
        log_info "Upgrading installed packages..."
        nspawn_run apt-get -o Acquire::Retries=3 -y \
            -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold upgrade
    fi

    resolved=$(nspawn_run sh -eu -c "$RESOLVE_PACKAGES_SCRIPT" sh "${DESKTOP_PACKAGES[@]}")
    while IFS= read -r line; do
        case $line in
            +*) install+=("${line#+}") ;;
            -*) skipped+=("${line#-}") ;;
        esac
    done <<< "$resolved"
    if (( ${#skipped[@]} > 0 )); then
        log_warn "Not available in $DEBIAN_RELEASE, skipped: ${skipped[*]}"
    fi

    nspawn_run apt-get -o Acquire::Retries=3 install -y --no-install-recommends \
        -o Dpkg::Options::=--force-confdef -o Dpkg::Options::=--force-confold "${install[@]}"
    nspawn_run apt-get clean
    restore_policy
}

setup_locale_hostname() {
    local locale_item entry hosts_file=$MACHINE_ROOT/etc/hosts

    log_info "Configuring locales and hostname..."
    for locale_item in en_US.UTF-8 ja_JP.UTF-8; do
        entry="$locale_item UTF-8"
        grep -qxF "$entry" "$MACHINE_ROOT/etc/locale.gen" 2>/dev/null || \
            printf '%s\n' "$entry" >> "$MACHINE_ROOT/etc/locale.gen"
    done
    nspawn_run locale-gen
    nspawn_run update-locale LANG=ja_JP.UTF-8 LANGUAGE=ja_JP:ja

    printf '%s\n' "$MACHINE_NAME" > "$MACHINE_ROOT/etc/hostname"
    if [[ ! -e $hosts_file ]]; then
        printf '127.0.0.1 localhost\n::1       localhost ip6-localhost ip6-loopback\n127.0.1.1 %s\n' \
            "$MACHINE_NAME" > "$hosts_file"
    elif ! grep -Eq "^[^#]*[[:space:]]${MACHINE_NAME//./\\.}([[:space:]]|\$)" "$hosts_file"; then
        if [[ -s $hosts_file && $(tail -c 1 -- "$hosts_file" | wc -l) -eq 0 ]]; then
            printf '\n' >> "$hosts_file"
        fi
        printf '127.0.1.1 %s\n' "$MACHINE_NAME" >> "$hosts_file"
    fi

    if ! systemctl --root="$MACHINE_ROOT" mask "${MASKED_UNITS[@]}" >/dev/null 2>&1; then
        log_warn "Could not mask ${MASKED_UNITS[*]} in the container; check for regular files in its /etc/systemd/system."
    fi
}

setup_account() {
    local passwd_entry uid_owner_entry primary_gid host_hash pw_status pw_state
    local -a device_gids=()

    passwd_entry=$(nspawn_run getent passwd "$TARGET_USER" || true)
    if [[ -z $passwd_entry ]]; then
        uid_owner_entry=$(nspawn_run getent passwd "$TARGET_UID" || true)
        [[ -z $uid_owner_entry ]] || \
            die "Container UID $TARGET_UID is already assigned to '${uid_owner_entry%%:*}'. Resolve this manually."

        primary_gid=$(nspawn_run sh -eu -c '
            target_gid=$1 target_group=$2
            if getent group "$target_gid" >/dev/null 2>&1; then
                printf "%s\n" "$target_gid"
                exit 0
            fi
            group_name=$target_group
            if getent group "$group_name" >/dev/null 2>&1; then
                group_name="hostgid$target_gid"
            fi
            groupadd --gid "$target_gid" "$group_name"
            printf "%s\n" "$target_gid"
        ' sh "$TARGET_GID" "$TARGET_GROUP")

        log_info "Creating container user '$TARGET_USER' (UID $TARGET_UID, GID $primary_gid)..."
        nspawn_run useradd --no-log-init --create-home --no-user-group \
            --uid "$TARGET_UID" --gid "$primary_gid" --shell /bin/bash "$TARGET_USER"
        passwd_entry=$(nspawn_run getent passwd "$TARGET_USER")
    fi

    IFS=: read -r _ _ CONTAINER_UID CONTAINER_GID _ CONTAINER_HOME _ <<< "$passwd_entry"
    [[ $CONTAINER_UID == "$TARGET_UID" ]] || \
        die "Container user '$TARGET_USER' has UID $CONTAINER_UID, but the host UID is $TARGET_UID. Resolve this manually."
    [[ $CONTAINER_HOME == /* && $CONTAINER_GID =~ ^[0-9]+$ ]] || \
        die "Could not determine the container user's home/GID."

    DRM=0
    if [[ -d /dev/dri ]] && grep -Eq '^[[:space:]]*[0-9]+[[:space:]]+drm$' /proc/devices; then
        DRM=1
        readarray -t device_gids < <(find /dev/dri -maxdepth 1 \( -name 'card*' -o -name 'renderD*' \) -type c \
            -exec stat -c %g {} + | sort -un)
    else
        log_warn "Host DRM devices are unavailable; GPU passthrough omitted (re-run --setup after the GPU driver loads)."
    fi

    nspawn_run sh -eu -c "$CONTAINER_ACCOUNT_SCRIPT" sh \
        "$TARGET_USER" "$TARGET_UID" "$CONTAINER_GID" "$CONTAINER_HOME" \
        ${device_gids[@]+"${device_gids[@]}"}

    host_hash=$(getent shadow "$TARGET_USER" | cut -d: -f2 || true)
    if [[ $host_hash == '$'* ]]; then
        printf '%s:%s\n' "$TARGET_USER" "$host_hash" | nspawn_pipe chpasswd -e
        log_info "Container password for '$TARGET_USER' synced from the host."
    fi

    pw_status=$(nspawn_run passwd --status "$TARGET_USER")
    read -r _ pw_state _ <<< "$pw_status"
    if [[ $pw_state != P ]]; then
        if [[ -t 0 && -t 1 ]]; then
            log_warn "Container password is not set; set it now."
            nspawn_tty passwd "$TARGET_USER"
        else
            log_warn "The container account has no usable password. Set one later with:"
            log_warn "  sudo machinectl shell $MACHINE_NAME /usr/bin/passwd $TARGET_USER"
        fi
    fi
}

setup_user_files() {
    HOST_FONT_DIR=$TARGET_HOME/.local/share/fonts
    WANT_XAUTH=0
    WANT_FONTS=0
    if [[ $TARGET_HOME$CONTAINER_HOME == *[:$'\n']* ]]; then
        log_warn "Skipping .Xauthority and font binds: ':' or newline in a home path."
    else
        if [[ -f $TARGET_HOME/.Xauthority ]]; then WANT_XAUTH=1; fi
        if [[ -d $HOST_FONT_DIR ]]; then WANT_FONTS=1; fi
    fi

    nspawn_run --user="$TARGET_USER" sh -eu -c "$CONTAINER_USER_SETUP_SCRIPT" sh \
        "$CONTAINER_HOME" "$WANT_XAUTH" "$WANT_FONTS" || \
        die "Cannot write to ${CONTAINER_HOME} in the container (check ownership/permissions/chattr)."
}

setup_host_wiring() {
    local env_script service_dropin nspawn_config
    local -a binds

    if [[ ! -e /var/lib/systemd/linger/$TARGET_USER ]]; then
        log_info "Enabling linger for '$TARGET_USER' (keeps $HOST_RUNTIME_DIR available)..."
        write_file "$STATE_DIR/linger" 0600 "$TARGET_USER"
        loginctl enable-linger "$TARGET_USER"
    fi
    systemctl start "user-runtime-dir@${TARGET_UID}.service"
    systemctl start "user@${TARGET_UID}.service"
    [[ -d $HOST_RUNTIME_DIR && $(stat -c %u -- "$HOST_RUNTIME_DIR") == "$TARGET_UID" ]] || \
        die "Host runtime directory $HOST_RUNTIME_DIR is missing or not owned by UID $TARGET_UID."
    [[ -d /tmp/.X11-unix ]] || install -d -m 1777 /tmp/.X11-unix

    env_script=$(printf '%s Do not edit.\nif [ -z "${SUBSPACE_ENV_LOADED:-}" ]; then\n    SUBSPACE_ENV_LOADED=1\n    SUBSPACE_MACHINE=%s\n    _subspace_rt=%s\n    _subspace_uid=%s\n    _subspace_host_home=%s\n    _subspace_cont_home=%s\n' \
        "$MANAGED_MARKER" \
        "$(sh_quote "$MACHINE_NAME")" \
        "$(sh_quote "$HOST_RUNTIME_MOUNT")" \
        "$(sh_quote "$TARGET_UID")" \
        "$(sh_quote "$TARGET_HOME")" \
        "$(sh_quote "$CONTAINER_HOME")")
    env_script+=$'\n'"${HOST_ENV_SCRIPT_BODY%$'\n'}"
    backup_unmanaged_file "$HOST_ENV_SCRIPT_PATH"
    write_file "$HOST_ENV_SCRIPT_PATH" 0644 "$env_script"

    binds=(
        "Bind=${HOST_RUNTIME_DIR}:${HOST_RUNTIME_MOUNT}"
        "BindReadOnly=/tmp/.X11-unix:/tmp/.X11-unix"
    )
    if (( DRM )); then
        binds+=("Bind=/dev/dri:/dev/dri")
    fi
    if (( WANT_XAUTH )); then
        binds+=("BindReadOnly=$(systemd_quote "$TARGET_HOME/.Xauthority:$CONTAINER_HOME/.Xauthority")")
    fi
    if (( WANT_FONTS )); then
        binds+=("BindReadOnly=$(systemd_quote "$HOST_FONT_DIR:$CONTAINER_HOME/.local/share/fonts")")
    fi

    nspawn_config="$MANAGED_MARKER

[Exec]
PrivateUsers=no
ResolvConf=bind-host
Timezone=copy

[Network]
Private=no
VirtualEthernet=no

[Files]
$(printf '%s\n' "${binds[@]}")"
    backup_unmanaged_file "$NSPAWN_CONFIG"
    write_file "$NSPAWN_CONFIG" 0644 "$nspawn_config"

    service_dropin="$MANAGED_MARKER Do not edit.

[Unit]
Requires=user@${TARGET_UID}.service
After=user@${TARGET_UID}.service"
    if (( DRM )); then
        service_dropin+=$'\n\n[Service]\nDeviceAllow=char-drm rw'
    fi
    mkdir -p -- "$SERVICE_DROPIN_DIR"
    backup_unmanaged_file "$DROPIN_PATH"
    write_file "$DROPIN_PATH" 0644 "$service_dropin"
}

wait_for_boot() {
    local state='' i
    for (( i = 0; i < 30; i++ )); do
        state=$(systemctl --machine="$MACHINE_NAME" is-system-running 2>/dev/null || true)
        case $state in running|degraded) break ;; esac
        sleep 1
    done
    case $state in
        running)
            log_info "The container booted cleanly."
            ;;
        degraded)
            log_warn "The container booted, but some units failed:"
            systemctl --machine="$MACHINE_NAME" list-units --failed --no-legend --no-pager >&2 || true
            ;;
        *)
            log_warn "Could not confirm that the container finished booting (state: ${state:-unknown})."
            log_warn "  journalctl -M $MACHINE_NAME -b --no-pager | tail"
            ;;
    esac
}

start_container() {
    log_info "Starting $SERVICE..."
    systemctl daemon-reload
    if ! systemctl enable --now "$SERVICE"; then
        journalctl -u "$SERVICE" -n 30 --no-pager >&2 || true
        die "Failed to start $SERVICE."
    fi
    systemctl is-active --quiet "$SERVICE" || die "The container service did not become active."
    wait_for_boot
}

# --- Commands -------------------------------------------------------------------

cmd_setup() {
    require_root
    need_cmds systemd-nspawn systemctl loginctl getent flock mktemp chroot tr id stat awk find sort cut date head tail wc
    [[ -d /run/systemd/system ]] || die "The host must be running systemd."
    load_target_user
    resolve_arch
    init_paths
    acquire_lock
    systemctl cat "$SERVICE" >/dev/null 2>&1 || \
        die "Unit '$SERVICE' not found. Install the host's systemd-container package."

    log_info "Machine: $MACHINE_NAME ($DEBIAN_RELEASE/$DEBIAN_ARCH)"
    log_info "Host user: $TARGET_USER (UID=$TARGET_UID, GID=$TARGET_GID/$TARGET_GROUP), home: $TARGET_HOME"
    log_info "Container root: $MACHINE_ROOT"

    stop_container
    setup_rootfs
    setup_packages
    setup_locale_hostname
    setup_account
    setup_user_files
    setup_host_wiring
    start_container

    SETUP_OK=1
    log_info "Ready: sudo machinectl shell ${TARGET_USER}@${MACHINE_NAME}"
    log_info "Remove it completely with: sudo bash ${0##*/} --remove"
}

is_subspace_machine() {
    local f
    [[ -d $STATE_DIR ]] && return 0
    for f in "$NSPAWN_CONFIG" "$HOST_ENV_SCRIPT_PATH"; do
        if [[ -f $f && ! -L $f ]] && is_managed_header "$(head -n 1 -- "$f")"; then
            return 0
        fi
    done
    return 1
}

has_mounts_under() {
    awk -v p="$1" '$5 == p || index($5, p "/") == 1 { found = 1 } END { exit !found }' /proc/self/mountinfo
}

other_machine_using_uid() {
    local uid=$1 f name
    for f in /etc/systemd/nspawn/*.nspawn; do
        [[ -f $f && ! -L $f && $f != "$NSPAWN_CONFIG" ]] || continue
        is_managed_header "$(head -n 1 -- "$f")" || continue
        if grep -Eq "^Bind=\"?/run/user/$uid:" "$f"; then
            name=${f##*/}
            printf '%s\n' "${name%.nspawn}"
            return 0
        fi
    done
    return 1
}

restore_linger() {
    local user=$1 uid other re='^[a-zA-Z_][a-zA-Z0-9_.-]*\$?$'
    [[ $user =~ $re ]] || return 0
    uid=$(id -u -- "$user" 2>/dev/null) || return 0
    [[ -e /var/lib/systemd/linger/$user ]] || return 0
    other=$(other_machine_using_uid "$uid" || true)
    if [[ -n $other ]]; then
        if [[ -d $STATE_BASE_DIR/$other ]]; then
            write_file "$STATE_BASE_DIR/$other/linger" 0600 "$user"
        fi
        log_info "Linger for '$user' kept: '$other' still uses it."
    else
        loginctl disable-linger "$user"
        log_info "Disabled linger for '$user' (it was enabled by $APP_TITLE)."
    fi
}

cmd_remove() {
    local path id host_id linger_user='' stale
    local -a trees=() kept=()

    require_root
    need_cmds systemctl loginctl flock awk id head grep
    init_paths
    acquire_lock

    if ! is_subspace_machine; then
        if [[ -e $MACHINE_ROOT || -L $MACHINE_ROOT || -e $NSPAWN_CONFIG ]]; then
            die "'$MACHINE_NAME' was not set up by $APP_TITLE (no managed files found); refusing to remove it."
        fi
        log_info "Nothing to remove: '$MACHINE_NAME' does not exist."
        return 0
    fi

    trees=("$MACHINE_ROOT")
    for stale in "$MACHINES_DIR/.$MACHINE_NAME.staging."*; do
        if [[ -d $stale && ! -L $stale ]]; then trees+=("$stale"); fi
    done

    log_info "This will completely remove the $APP_TITLE container '$MACHINE_NAME':"
    printf '  - stop and disable %s\n' "$SERVICE"
    printf '  - delete %s and everything in it, including the container user'"'"'s home\n' "$MACHINE_ROOT"
    printf '  - delete its nspawn configuration, service drop-in and state\n'
    printf '  Files in your host home directory are not touched.\n'
    confirm "Remove it permanently?" || die "Aborted."

    if [[ -f $STATE_DIR/linger ]]; then
        linger_user=$(head -n 1 -- "$STATE_DIR/linger")
    fi

    log_info "Stopping $SERVICE..."
    if systemctl is-active --quiet "$SERVICE"; then
        systemctl stop "$SERVICE"
    fi
    systemctl disable "$SERVICE" >/dev/null 2>&1 || true
    systemctl reset-failed "$SERVICE" 2>/dev/null || true

    for path in "${trees[@]}"; do
        [[ ! -L $path ]] || die "Refusing to remove a symlink: $path"
        if [[ -e $path ]] && has_mounts_under "$path"; then
            die "Mounts are still active under $path; refusing to delete it."
        fi
    done

    id=''
    if [[ -f $MACHINE_ROOT/etc/machine-id && ! -L $MACHINE_ROOT/etc/machine-id ]]; then
        read -r id < "$MACHINE_ROOT/etc/machine-id" || true
    fi
    host_id=''
    read -r host_id < /etc/machine-id || true

    for path in "${trees[@]}"; do
        if [[ -e $path ]]; then
            log_info "Deleting $path ..."
            rm -rf --one-file-system -- "$path"
            [[ ! -e $path ]] || die "Could not completely remove $path."
        fi
    done

    if [[ $id =~ ^[0-9a-f]{32}$ && $id != "$host_id" ]]; then
        for path in "/var/log/journal/$id" "/run/log/journal/$id"; do
            if [[ -L $path || -d $path ]]; then
                rm -rf --one-file-system -- "$path"
            fi
        done
    fi

    remove_if_managed "$NSPAWN_CONFIG"
    remove_if_managed "$DROPIN_PATH"
    rmdir -- "$SERVICE_DROPIN_DIR" 2>/dev/null || true
    rmdir -- /etc/systemd/nspawn 2>/dev/null || true
    systemctl daemon-reload

    for path in "$NSPAWN_CONFIG".backup.* "$DROPIN_PATH".backup.*; do
        if [[ -e $path ]]; then kept+=("$path"); fi
    done

    rm -rf --one-file-system -- "$STATE_DIR"
    rmdir -- "$STATE_BASE_DIR" 2>/dev/null || true

    if [[ -n $linger_user ]]; then
        restore_linger "$linger_user"
    fi

    log_info "Removed '$MACHINE_NAME'."
    if (( ${#kept[@]} > 0 )); then
        log_info "Kept backups of files that existed before $APP_TITLE (delete them if you do not need them):"
        printf '  %s\n' "${kept[@]}"
    fi
}

main() {
    parse_args "$@"
    trap on_error ERR
    trap cleanup EXIT
    trap 'exit 130' INT
    trap 'exit 143' TERM
    trap 'exit 129' HUP
    case $COMMAND in
        setup)  cmd_setup ;;
        remove) cmd_remove ;;
    esac
}

if [[ ${BASH_SOURCE[0]} == "$0" ]]; then
    main "$@"
fi
