# Subspace 仕様書

> Linux 版 WSL2。ホストカーネルを共有する `systemd-nspawn` 上に、systemd init 付きの完全なディストリビューションを 1 コマンドで作成・起動し、GUI・GPU・音声・ファイル・URL・開発ツールをホストと透過的に統合する。Rust 製。サーバーレス（開発者は一切のリモートサービスを運用しない）。

この仕様書は領域別のファイルに分かれている。**§番号は全ファイルを通した通し番号**で、本文中の「§9.1」はファイル名に関係なく同じ節を指す。

## 1. 読み方

### 1.1 記法

| 記法 | 意味 |
| --- | --- |
| 無印 | 確定した仕様。実装は従う |
| 〔M0〕 | 技術検証（§14 M0）で確定する項目。確定するまで実装は仮置きとし、仮置きの箇所を feature flag か定数で分離する。勝手に決めて固定しない |
| 〔仮〕 | 暫定値。測定で更新する |
| 〔公開時〕 | 公開リポジトリが確定した時点で定める項目 |
| 「〜する」「〜しない」 | 必須（MUST / MUST NOT） |
| 「推奨」「望ましい」 | 推奨（SHOULD） |
| `<m>` `<uid>` `<snap>` `<id>` | プレースホルダ。`<m>` はマシン名、`<uid>` は所有者の UID、`<id>` は `io.github.<org>.subspace`（`<org>` は〔公開時〕） |
| §N / §N.M | 節への参照。ファイルは §→ファイルの対応表（1.3）で引く |
| D01〜 / 要件 ID | 設計判断（§2）と要件（§17）の識別子 |

### 1.2 読む順序

1. 全体像: 本ファイルの 1〜3 → `01-overview.md` → `03-architecture.md`
2. 実装する領域の章と、その章が参照する正本（1.4）
3. 契約（`13-contracts.md`）と要件 ID（`14-requirements.md`）
4. 実装者向けの規約: `AGENTS.md`

### 1.3 ファイル一覧

| ファイル | 節 | 決めること | 主な関連クレート | 主なマイルストーン |
| --- | --- | --- | --- | --- |
| `01-overview.md` | §1 | 目的・非目的・設計原則・「最小設定」の範囲・前提環境・ホスト互換性 | 全体 | M0 |
| `02-decisions.md` | §2 | 設計判断 D01〜（決定と理由） | 全体 | M0 |
| `03-architecture.md` | §3 | 構成・責務分離・信頼境界・通信の分類・既知のリスク | 全体 | M1 |
| `04-files-config.md` | §4 §5 | ファイル配置と権限・`machine.toml` / `policy.toml` / `config.toml`・資源既定値 | `subspace-config` | M1〜M2 |
| `05-security.md` | §6 | プロファイル・Polkit Action・認可マトリクス・監査・境界防御 | `subspace-daemon` | M1〜M5 |
| `06-cli.md` | §7 | CLI 構文・用語・解釈規則・破壊的操作・出力・終了コード | `subspace-cli` | M1〜M3 |
| `07-runtime.md` | §8 | 状態遷移・実行プロトコル・実行セッション・自動停止・起動構成 | `subspace-daemon` `subspace-agent` | M1 |
| `08-images-storage.md` | §9 | イメージ取得・provision・作成・ストア・スナップショット・アーカイブ | `subspace-store` | M1〜M3 |
| `09-desktop.md` | §10 | Wayland・Xwayland・音声・通知・Portal・URL・SSH/Git・機能対応表 | `subspace-bridge` `subspace-agent` | M4〜M5 |
| `10-devices-network.md` | §11 | デバイスクラス・GPU・ネストされたサンドボックス・ネットワーク | `subspace-daemon` | M2〜M5 |
| `11-diagnostics.md` | §12 | `doctor` と `info` | `subspace-cli` | M1 |
| `12-testing-roadmap.md` | §13 §14 §15 | テスト・性能目標・ロードマップ・審議事項 | 全体 | M0〜M6 |
| `13-contracts.md` | §16 | IPC・ファイル形式・エラーコード・Polkit 定義・JSON 出力 | `subspace-proto` | M1 |
| `14-requirements.md` | §17 | 要件 ID とテスト・マイルストーンの対応 | 全体 | M1〜M5 |
| `AGENTS.md` | — | 実装者（人・AI）向けの規約 | 全体 | — |

### 1.4 正本（同じ事実を複数箇所に書かない）

同じ事実が複数の章に現れる場合、**正本**だけが定義であり、他の章は参照または導出である。食い違いを見つけたら正本に合わせる。

| 事実 | 正本 | 他の章での扱い |
| --- | --- | --- |
| `machine.toml` のキー・型・既定のコメント | §5.1 | §7・§11・§12 は参照する |
| 資源の既定値・許容範囲 | §5.2 | §5.1 の例と §12.2 の例は §5.2 から導く |
| プロファイル別の既定デバイスと利用可能クラス | §6.1 | §5.1・§11.1 は参照する |
| デバイスクラスのノードと認可 | §11.1 | §6.5 は認可の対応のみ |
| Polkit Action の定義 | §6.2 | 操作と Action の対応は §6.5 |
| ネットワークの挙動 | §11.4 | §3.4 は通信の分類、§5.1 はキー |
| ストア・ランタイムのパスと権限 | §4 | §6.4 は検証規則 |
| 状態遷移 | §8.1 | — |
| nspawn と unit の構成 | §8.7 | §2 D06 は決定のみ |
| イメージの信頼 | §9.1 | §5.3 は設定値、§2 D03 は決定のみ |
| IPC・ファイル形式・エラーコード | §16 | §7.6 は終了コード |
| 要件とテストの対応 | §17 | §13 はテストの種別 |
| ホスト・コンポジタの対応状況 | `compat.toml`（§1.6、§16.5） | §10.6 は機能別の対応 |

## 2. 用語

| 用語 | 意味 |
| --- | --- |
| ホスト / ゲスト | ホスト = Subspace を実行する Linux。ゲスト = nspawn 内のディストロ |
| マシン | 1 つのゲスト環境（rootfs・home・スナップショット・設定）。名前 `<m>` はユーザー単位 |
| 所有者 | マシンを作ったホストのユーザー（`machine.toml` の `owner`） |
| ストア | `/var/lib/subspace`。btrfs（ネイティブまたはループバック） |
| upstream | 取得・検証・展開しただけの上流 OCI イメージ（段階 1） |
| ベース | provision 済みのローカルイメージ（段階 2）。マシンの元になる RO subvolume |
| provision | upstream に systemd 等を導入してベースを作る処理（root・userns なし） |
| seal | provision の結果をベース（RO subvolume）として確定すること |
| finalize | ベースからマシンを作る処理（snapshot・ユーザー・machine-id・設定）。コミット点は `.partial` の `rename` |
| `.partial` / `.deleting` | 作成途中・削除途中の成果物。通常の名前では現れず、起動・実行・`export` の対象にならない |
| Warm Path / Cold Path | Warm = マシンが稼働中で agent へ直接接続して実行する経路（daemon を経由しない）。Cold = 起動が必要な経路 |
| 実行セッション | `run` 1 回で作られる cgroup 単位（ID は `r-` + 6 桁の 16 進）。§8 で単に「セッション」と書くときはこれを指す |
| GUI セッション | ホストのグラフィカルログイン。bridge の寿命はこれに従う |
| 管理者 / 所有者（認可） | 管理者 = Polkit の `auth_admin` / `auth_admin_keep`。所有者 = `auth_self`（所有者 UID の本人認証）。「所有者照合」は Polkit を使わず UID の一致のみを確認する（§6.5） |
| 差分 | 権限が増える変更の内容。Polkit の認可は差分の機械可読なハッシュに束縛する（§6.2） |
| 発行元の確認 | イメージの出所を、署名検証または `pin` との一致で確かめること（§9.1） |
| `pin` | `images.toml` に同梱した、Subspace のリリース時点で確認した上流 digest |
| security context | `wp_security_context_v1`。コンポジタに「サンドボックスのクライアント」として接続を登録する Wayland プロトコル |
| `direct` | security context を使わず、ホストの Wayland ソケットを直接公開する（明示同意） |
| bridge / agent / daemon | ホストのユーザー側（bridge）・ゲスト側（agent）・ホストの root（daemon）の各プロセス（§3.1） |
| XWM | X11 ウィンドウの管理を担うクライアント。ゲスト内では `subspace-agent xwm` が担う（§10.1） |
| crash-consistent | 電源断直後相当の整合性。アプリケーションの整合性は保証しない（§9.4） |
| `once` / `always` | bind の適用範囲。once = 稼働中のみ、always = `machine.toml` に記録して以後も適用（§7.3） |


---

# Subspace 仕様書 — 概要・原則・前提環境

> **節:** §1　**決めること:** 目的・非目的・設計原則・「最小設定」の範囲・前提環境・ホスト互換性　**関連クレート:** 全体　**マイルストーン:** M0  
> 記法・用語・正本の対応: `00-index.md`

## 1. 概要

### 1.1 目的

1. `subspace <m> [cmd]` で独立した Linux 環境のコマンドを数 ms のオーバーヘッドで実行する。
2. Wayland GUI・GPU・音声・URL・SSH/Git 認証を、ホストネイティブ並みの操作感と性能で使う。
3. ホストの root と HOME を汚さず、ディストロ別の開発・ゲーム環境を作成・複製・スナップショットできる。
4. 作成・起動・削除・スナップショット・アプリ公開・診断を単一 CLI で管理する。
5. 付与した権限・公開した資源・隔離の強さを、いつでも `info` で確認でき、破壊的操作は実行前に影響を確認でき、失敗しても残骸とデータ破損を残さない。

### 1.2 非目的

- 未信頼コードへの VM 相当の隔離（`isolated` でも共有カーネル上の userns 隔離まで。悪意あるコードの実行には使わない）。
- 非 systemd ホスト、X11 セッションのホスト、マルチテナント共有サーバー、異アーキテクチャ。
- Docker / Kubernetes 領域。
- ゲストからホストの任意コマンド実行（許可スキームの URI と許可領域のファイルを開く要求のみ中継する）。
- ゲストのアウトバウンド通信の制限（§3.4、§11.4）。
- 画面共有・カメラ・Bluetooth・印刷・アクセシビリティ（AT-SPI）の統合（§10.6 の対応表に「非対応」として明記する）。

### 1.3 設計原則

1. **最小設定:** 対応環境（§1.6）では、初回セットアップ後に追加設定なしで GUI・音声・GPU が動く。何が自動で、何に同意・認証が必要かは §1.4 で定義する。
2. **委譲:** マウント・cgroup・ID マッピング・コンテナ管理は systemd（nspawn / machined）とカーネルに任せる。
3. **権限追加ごとに認可:** 権限が拡大する操作は、権限の種類ごとに分割した Polkit Action で認可する（§6.2）。マシン単位・操作種別をまたぐ一括承認はしない。日常の起動・実行に認証は不要（`root` 実行を除く）。
4. **暗黙のフォールバック禁止:** 要件を満たせなければ理由と解決手順を示して失敗する。緩和は明示同意を `machine.toml` に記録する。
5. **安全性とデータ整合性を、性能と利便性より優先する:** 速度のために整合性の弱い保存処理・回収不能な一時データ・暗黙のフォールバックを導入しない。
6. **ステートレスな管理層:** 独自 DB なし。状態は `machine.toml`・btrfs・machined から復元できる。実行時生成物は `/run` のみ。
7. **機能単位の最小公開:** `/run/user/<uid>`、セッション D-Bus、ホスト X11 を丸ごと共有しない。
8. **HOME 分離 + 同一パス bind:** ゲスト HOME は専用ボリューム。ホストのデータは明示 bind したディレクトリのみ、ホストと同一の絶対パスで公開する。
9. **rootfs への書き込みを限定する:** ホスト側プロセスが起動のたびにゲスト rootfs へ書くことはしない。書き込みは (a) 作成時（provision / finalize / clone）、(b) ゲスト内の標準ツール（`systemd-sysusers`、`ldconfig`、`localedef`）による管理対象エントリ、(c) bind 用の空マウントポイント作成のみ。起動ごとに変わる値は `/run`。nspawn が起動時にゲストへ書き得る機能（`resolv.conf`・`localtime`・`machine-id`・journal の自動処理）は無効化または作成時の確定に置き換える（§8.7）。
10. **サーバーレス:** レジストリ・更新サーバー・鍵サーバー・テレメトリ・アカウントを持たない。Subspace 自身が行う通信は §3.4 に列挙したものに限る。
11. **見えること・戻せること:** 実効設定と付与権限は常に確認できる（`info`）。破壊的操作は実行前に対象と影響を表示し、`--dry-run` で予行できる。長時間処理は段階を表示し、中断・失敗後に残骸を残さず、完了済みの成果物は再利用する。
12. **トランザクション的な作成:** マシン・イメージ・スナップショットは、完成した時点で初めて通常の名前で現れる。途中状態は識別可能な名前（`.partial`）に隔離され、起動・実行の対象にならない。

### 1.4 「最小設定」の範囲

「最小設定」とは、**対応環境では基本設定が不要であり、未対応の機能や追加の権限が必要な場合は、その理由と手順を表示する**ことを指す。次の 3 区分で責務を定める。

| 区分 | 内容 |
| --- | --- |
| 自動（認証・追加操作なし） | 初回セットアップ後の `start` / `stop` / `run`、Wayland GUI（`wp_security_context_v1` 対応コンポジタ）、Xwayland（ゲスト内 XWM 経由。方式は〔M0〕）、音声再生、AMD / Intel GPU（render node）、通知・URL 起動、ループバック限定のポート転送、`fuse` / `kvm` デバイス、ホスト環境の変化への追従（コンポジタ再起動後の security context 再登録・ホスト GID 同期。再起動前に開いていた GUI アプリは再起動が必要） |
| 同意・認証が必要 | 初回 `setup`（ストア作成。ループバックの場合はサイズの同意）、初回 provision（管理者認証・数分・ネットワーク）、プロファイルの選択、`integrated` の作成（管理者認証）、発行元を確認できないイメージ（署名・pin のどちらも成立しないもの）の受け入れ、権限の追加（§6.2 の各 Action）、bind 範囲の追加（`once` / `always` の確認）、ホスト loopback 到達・外部ポート公開 |
| 環境依存（理由と手順を表示して失敗または制限） | `wp_security_context_v1` 非対応コンポジタ（明示同意で `direct`）、PipeWire 非搭載ホスト（音声非対応）、NVIDIA（ホスト側で CDI 生成が前提）、AppArmor / SELinux による userns 制限、btrfs 不可のホスト（ループバック作成に同意が必要）、カーネル・systemd 版不足 |

初回の標準手順は次の 3 手とする。

```text
subspace setup                      # ホストごとに 1 回（ストア作成）
subspace new dev ubuntu:24.04       # プロファイル選択 → 取得・provision → 作成
subspace dev                        # 起動して実行
```

`new` が未セットアップを検出した場合、対話端末では `setup` の実行を提案し、同意があれば `setup` と同一の処理を呼ぶ。非対話では失敗し `subspace setup` を案内する。ストレージ作成などホスト資源に影響する初回操作は、「最小設定」を理由に同意を省略しない。

### 1.5 前提環境

| 項目 | 要件 |
| --- | --- |
| カーネル | Linux 6.7 以上、cgroup v2（unified）、btrfs、idmapped mount、`SO_PEERPIDFD`、btrfs simple quota（6.7 以降） |
| systemd | 255 以上（`systemd-container` を含む）。最低版は〔M0〕の機能検出で確定 |
| セッション | Wayland（`wp_security_context_v1` 推奨）、Polkit（認証エージェント。端末のみの場合は `pkttyagent`）、`passt`（`pasta`）、PipeWire（音声利用時）、デスクトップ Portal（URL・ファイルを開く場合） |
| アーキテクチャ | ゲスト = ホスト（`x86_64` / `aarch64`） |
| LSM | SELinux / AppArmor の有無と設定を `doctor` が検査する（§12）。制限が要件を阻害する場合は理由と対処を示して失敗する |
| ユーザー | `integrated` では、ホスト所有者の UID / GID が 0〜65535 の範囲にあること（範囲外は `isolated` を案内して失敗） |

ホストとゲストの systemd は別個に版管理する。ゲストの最低版は provision レシピで定義する。

### 1.6 ホスト互換性マトリクス

ゲストの対応ディストロ（§9.1）とは別に、ホスト環境の対応状況を `data/compat.toml`（`/usr/share/subspace/compat.toml`）で管理する。`doctor` はこのファイルと実環境を突き合わせて結果を表示する。

**状態の定義:**

| 状態 | 意味 |
| --- | --- |
| 動作確認済み | VM 統合テスト・GUI E2E（§13）で検証済み。確認した版を記録する |
| 制限付き | 動作するが、機能の一部が欠ける、または明示同意（`direct` など）が必要。制限内容を記録する |
| 未検証 | 検証していない。動作は保証しない |
| 非対応 | 要件を満たさない（理由を記録） |

**機能別の要件:**

| 機能 | 必須要件 | 満たさない場合 |
| --- | --- | --- |
| コア（作成・起動・実行） | カーネル 6.7+、cgroup v2、systemd 255+、btrfs、Polkit | `setup` / `new` が失敗 |
| `isolated` | idmapped mount（btrfs 上）、userns | 作成・起動が失敗（フォールバックなし） |
| ネットワーク | `passt` / `pasta`（最低版は〔M0〕） | 起動が失敗 |
| GUI（security-context） | `wp_security_context_v1` 対応コンポジタ | 明示同意で `direct`、または GUI 不可 |
| 音声 | PipeWire（security context 対応版） | 音声非対応 |
| URL・ファイル起動 | ホストの Desktop Portal | CLI 用途のみ動作 |
| NVIDIA | ホスト側で生成済みの CDI spec | `gpu` が失敗し手順を表示 |

**ホスト環境の検証対象（初期状態はすべて「未検証」。〔M0〕で埋める）:**

| ホスト | カーネル / systemd | デスクトップ・コンポジタ | 状態 |
| --- | --- | --- | --- |
| Fedora Workstation / KDE Spin | 要件充足見込み | GNOME（Mutter）、KDE Plasma（KWin） | 未検証 |
| Ubuntu 24.04 LTS 以降 | 要件充足見込み | GNOME（Mutter）。`apparmor_restrict_unprivileged_userns` に注意 | 未検証 |
| Debian 13 以降 | 要件充足見込み | GNOME、KDE Plasma | 未検証 |
| Arch Linux | 要件充足 | KDE Plasma、Sway、Hyprland | 未検証 |
| Ubuntu 22.04 LTS | systemd 249 | — | 非対応（systemd 版不足） |
| Debian 12 | カーネル 6.1・systemd 252 | — | 非対応（カーネル・systemd 版不足） |
| RHEL 9 系 | カーネル 5.14・systemd 252 | — | 非対応（カーネル・systemd 版不足） |

各行について、カーネル・systemd・btrfs・idmapped mount・pasta・Wayland プロトコル・PipeWire・Portal・LSM の確認版を `compat.toml` に記録し、リリースごとに更新する。GUI・音声・IME・Portal の機能別状態は §10.6 に定義する。


---

# Subspace 仕様書 — 設計判断

> **節:** §2　**決めること:** 設計判断 D01〜（決定と理由）　**関連クレート:** 全体　**マイルストーン:** M0  
> 記法・用語・正本の対応: `00-index.md`

## 2. 設計判断

各決定は ID（D01〜）で参照する。要件 ID（§17）は決定 ID と対応する。

### D01 基盤

- **決定:**
  - nspawn + 共有カーネル。
  - VM は採用しない（将来 `vm` backend、§14）
- **理由:** Linux では共有カーネルの方が GPU・入力・GUI の統合と性能で優れる

### D02 イメージ

- **決定:**
  - **公式イメージを配布しない。** ディストロ公式 OCI イメージを取得し、手元で **provision**（systemd 等を導入）してローカルのベースイメージを生成・キャッシュする。
  - 任意 rootfs は `image load`
- **理由:**
  - 開発者がレジストリを運用せず、署名鍵管理も不要。
  - provision はディストロ別の宣言的レシピ 1 つで、結果は btrfs の RO subvolume としてキャッシュされる（§9.1）

### D03 イメージの信頼

- **決定:**
  - 署名検証を既定で必須（`verify = "required"`）。
  - 発行元の確認は次の 2 経路のいずれか。
  - (1) ベンダー署名（cosign / Sigstore）の検証。
  - (2) パッケージに同梱した `images.toml` の `pin`（上流 digest）との一致（信頼の根は Subspace パッケージの署名）。
  - 署名の検証に失敗したら停止。
  - どちらも成立しないイメージは、digest と取得元を表示して利用者が明示同意した場合のみ受け入れる
- **理由:**
  - digest 検証は取得内容の完全性しか保証せず、発行元の真正性を保証しない。
  - 取得物を root で provision するため、発行元確認を既定にする（§9.1）。
  - 上流が署名を提供しない場合でも、同意の常態化を避けるため `pin` を用意する

### D04 ストレージ

- **決定:** **btrfs 一本。** `/var/lib/subspace` が btrfs ならそのまま、そうでなければ `setup` が利用者の同意を得て sparse ループバック btrfs（zstd 圧縮）を作成
- **理由:** snapshot・復元・quota・`--ephemeral` が同一経路で動く

### D05 配置

- **決定:**
  - 実体は `/var/lib/subspace` のみ。
  - nspawn へ `--directory=` で渡し、`/var/lib/machines` は使わない。
  - `machine.toml` はマシンのディレクトリ内。
  - マシン名は**ユーザー単位の名前空間**で、内部識別子は `<uid>` と `<m>` の組
- **理由:**
  - machined の image 探索に依存しない。
  - 複数ユーザーのホストで名前が衝突せず、他ユーザーのマシンは見えない

### D06 起動単位

- **決定:**
  - `subspace-daemon` が **transient unit** `subspace@<uid>-<m>.service` を型付きプロパティで起動。
  - ExecStart は `systemd-nspawn --keep-unit --boot --settings=no`（引数の完全な構成は §8.7）。
  - `.nspawn` と drop-in は生成しない。
  - machined 名は `subspace-<uid>-<m>`
- **理由:**
  - drift がなく、INI 文字列生成の事故もない。
  - `--keep-unit` で cgroup・`Delegate=yes`・`KillMode=mixed` を unit に一本化する

### D07 プロファイル

- **決定:**
  - `integrated`（信頼済みワークロード向け）/ `isolated`（UID 隔離）。
  - **既定プロファイルは持たない。** 対話端末では `new` が両者の違い（UID 隔離・ホスト共有・想定用途）を表示して選択させ、非対話では `--profile` 必須。
  - `config.toml` の `default_profile` に利用者が明示設定した場合のみ省略可。
  - `PrivateUsers=no` へのフォールバックは**存在しない**
- **理由:**
  - `isolated` を既定にすると GPU・デバイスが使えず「最小設定」の GUI・ゲーム用途と両立しない。
  - `integrated` を既定にすると利用者が隔離を誤認する。
  - 選択を明示させ、実効的な隔離状態を作成時概要と `info` で常に確認可能にする（§3.3）

### D08 `isolated` の ID 写像

- **決定:**
  - `--private-users=pick --private-users-ownership=map`（idmapped mount）。
  - `chown` へのフォールバックは行わず、idmapped mount が使えなければ失敗する
- **理由:** `auto` は `chown` に暗黙フォールバックし得て、「暗黙のフォールバック禁止」・データ整合性と矛盾する

### D09 ネットワーク

- **決定:**
  - 既定 `pasta`（ループバック限定転送）。
  - ホスト loopback へのゲストからの到達は既定で無効（ポート単位で許可）。
  - `host` は明示 opt-in。
  - `veth` は提供しない
- **理由:**
  - host netns 共有は抽象 UNIX ソケットと全ポートを露出する。
  - ホスト loopback の無認証サービスをゲストに晒さない

### D10 Wayland

- **決定:**
  - `security-context`（既定）/ `direct` / `off`。
  - 非対応コンポジタでは TTY で明示同意を取り `direct` を記録
- **理由:** 暗黙フォールバックの禁止

### D11 X11

- **決定:**
  - ゲスト内で rootless Xwayland を起動し、XWM（X ウィンドウ管理）を担う Wayland クライアント `subspace-agent xwm` を併走させる（xwayland-satellite と同種の方式。既存実装の採用か自作かは〔M0〕で決定）。
  - ホスト側 Xwayland は使わない
- **理由:**
  - コンポジタは通常、自分が起動した Xwayland にしか XWM 接続（と `xwayland_shell_v1`）を渡さない。
  - ゲスト内 Xwayland が単独で動いても X11 ウィンドウのフォーカス・配置・クリップボード橋渡しが成立しない（§10.1）

### D12 ソケット提供

- **決定:**
  - ホストのソケットは**ゲストへ直接 bind しない。** bridge が `host/` ディレクトリ内で自ら listen し、ディレクトリ単位でゲストへ bind する。
  - Wayland・PipeWire は security context に登録（バイト中継なし）。
  - SSH agent は fd 不要のため message フィルタ付き中継
- **理由:**
  - listen ソケットの inode が安定し、ホスト側の再起動で再 bind が不要になる。
  - 権限の弱い bridge がマウントを操作する必要もない

### D13 音声

- **決定:**
  - ゲスト内 `pipewire-pulse` → ホスト PipeWire（security context 経由）。
  - 既定は再生のみ。
  - 録音は `audio = "full"` の明示で許可（通常ソケットの共有であり、PipeWire 全体への接続を意味する。§10.2）
- **理由:** Pulse ソケットの直接共有を廃し、録音権限を分離する

### D14 実行の cgroup

- **決定:**
  - agent が `Delegate=yes` の配下に子 cgroup（実行セッション）を作り `clone3(CLONE_INTO_CGROUP)` で起動。
  - `kill` はシグナル送信と `cgroup.kill`（強制終了専用）を使い分ける
- **理由:** transient scope は D-Bus 往復が必要で 5 ms の目標と両立しない

### D15 ゲスト統合

- **決定:**
  - 静的 ro bind（`/run/subspace/guest`）+ ゲスト generator が `boot.json` から `/run` 配下にユニット・環境変数を生成。
  - ld.so 設定とロケールはゲスト内の標準ツールで更新
- **理由:** ホストのアップデートへ即時追従し、ホスト側から rootfs を書かない

### D16 ゲスト内 root

- **決定:**
  - ゲストに `sudo` / `su` 経路を作らない。
  - root が必要な操作は `run -u root`（Polkit 認可）。
  - 実行経路は daemon が machined の `OpenMachineShell`（PTY）で開く（§8.2）
- **理由:**
  - ゲスト内で認可を迂回して root 化する経路を作らない。
  - 引き換えに、ゲスト内のパッケージ更新などは都度 `run -u root` の認可を要する（§6.2）

### D17 資格情報

- **決定:**
  - `ssh_agent` と `git_credential` は既定 off。
  - Git は許可ホスト制
- **理由:** 任意ホストの保存済みトークンを引ける経路を作らない

### D18 bind ポリシー

- **決定:**
  - 許可ルート配下のみ。
  - ドット付きパスは既定拒否（管理者認可で例外化可）。
  - 資格情報ディレクトリは常時拒否。
  - `norbind` 既定。
  - 検証した fd を適用まで固定。
  - dst も検証。
  - すべての bind は `nosuid,nodev` で適用する
- **理由:**
  - 拒否リスト方式の取りこぼしと TOCTOU を防ぐ。
  - `integrated` のゲスト root（ホスト uid 0 と同番号）が bind 領域に setuid-root ファイルやデバイスノードを作り、ホスト側で昇格することを防ぐ

### D19 リソース既定

- **決定:**
  - すべての項目に具体的な既定値を定義し（§5.2）、起動時に算出した実効値を `info` に表示する。
  - 空文字は無効
- **理由:** 「空 = 何を意味するか」の曖昧さを排除し、ホスト資源を保護する

### D20 破壊的操作

- **決定:**
  - 実行前に対象・削除範囲・失われるものを表示し、確認を求める。
  - `--dry-run` を提供。
  - `snapshot restore` は直前状態の安全用 snapshot を自動作成
- **理由:** 取り返しのつかない操作を誤って実行させない

### D21 IPC

- **決定:**
  - NUL 終端 JSON（varlink 形式）+ `SCM_RIGHTS`。
  - 接続時にプロトコル版を交渉。
  - ピア識別は `SO_PEERCRED` + `SO_PEERPIDFD`。
  - メッセージとファイル形式の定義は §16
- **理由:** `varlinkctl` で検査でき、fuzz しやすい

### D22 命名

- **決定:**
  - コマンドは `subspace` / `subspaced`。
  - クレート名は `subspace-cli` / `subspace-daemon`。
  - マシン名は `[a-z][a-z0-9-]{0,31}` で、サブコマンド名および予約語（§7.2）と衝突不可。
  - 識別子 `<id>`（`sandbox_engine`・Polkit Action ID の接頭辞）は公開リポジトリの逆 DNS 名（`io.github.<org>.subspace`。`<org>` は公開時に確定）に固定
- **理由:** 独自ドメインを持たない

### D23 ランタイム・ストアの権限

- **決定:**
  - `/run/subspace/<uid>/<m>/` と `machines/u<uid>/` は root 所有 0700 + 所有者 uid への ACL。
  - ユーザー所有にするのはゲストへ bind する `ctl/` と `host/` のみ。
  - root の書き込みはユーザー所有ディレクトリへ行わない
- **理由:** 所有者がエントリを symlink に差し替え、root の書き込みを任意ファイルへ向ける攻撃を防ぐ（§4、§6.4）

### D24 ゲスト供給物の扱い

- **決定:**
  - ゲストが作るソケット・渡す fd・端末出力は非信頼として扱う。
  - ホストの端末 fd はゲストへ直接渡さない
- **理由:** `integrated` はゲスト側が同一 UID で `agent.sock` を偽装でき、端末 fd 経由でホストの端末を操作され得る（§8.2）

### D25 提供しない機能

- **決定:** `veth`、`gamepad` クラス（ゲームパッドは `input` クラスで扱う。§11.1）、`cp`、`unity` / `devcontainer` レシピ、`notify-send` shim、XFS / ext4 の個別対応、公式イメージ配布、自動更新、更新確認・テレメトリ
- **理由:** 委譲可能、重複、またはサーバーが必要


---

# Subspace 仕様書 — アーキテクチャ

> **節:** §3　**決めること:** 構成・責務分離・信頼境界・通信の分類・既知のリスク　**関連クレート:** 全体　**マイルストーン:** M1  
> 記法・用語・正本の対応: `00-index.md`

## 3. アーキテクチャ

### 3.1 構成と通信経路

```text
ホスト
  subspace (CLI, 同期) ──UDS──► subspaced（root, socket activation, idle 終了）
    │                            ├─ Polkit 認可・ポリシー・bind 検証・監査ログ
    │                            ├─ btrfs ストア / OCI 取得 / provision / ジョブ管理
    │                            └─ systemd1 / machine1 D-Bus（transient unit 起動）
    ├─ /run/subspace/<uid>/<m>/ctl/agent.sock ─► subspace-agent（ゲスト） ※ Warm Path は daemon 非経由
    └─ subspace-bridge@<m>（systemd --user, graphical-session に従属）
         └─ /run/subspace/<uid>/<m>/host/{wayland-0, pipewire-0, portal.sock, ssh-agent.sock}

ゲスト（subspace@<uid>-<m>.service = systemd-nspawn --keep-unit）
  systemd (PID 1) ─► systemd --user (linger)
                       ├─ subspace-agent.service（Delegate=yes：PTY・exec・cgroup）
                       ├─ xwayland.socket / xwayland.service（rootless・オンデマンド）+ subspace-agent xwm（XWM 役の Wayland クライアント）
                       ├─ pipewire-pulse（ホスト PipeWire へ接続）
                       └─ subspace-agent dbus（通知・Portal・xdg-open。D-Bus activation）
```

| コンポーネント | 実行場所・権限 | 責務 |
| --- | --- | --- |
| `subspace`（`subspace-cli`） | ホスト・一般ユーザー | CLI。Warm Path は非同期ランタイムなしで agent へ直接接続。進捗・エラーの整形表示。`doctor` と `info` を内包 |
| `subspaced`（`subspace-daemon`） | ホスト・root | ポリシー検証、transient unit 構築、ストア・OCI・provision、長時間処理のジョブ管理、状態機械、マウント操作、監査ログ |
| `subspace-bridge` | ホスト・`systemd --user`（マシンごと） | Security Context 登録、Portal・通知・URL・Git 認証、アプリ export、`autostart = "login"` のマシン起動要求。マウントは操作しない |
| `subspace-agent` | ゲスト・一般ユーザー（musl 静的、multi-call） | exec コア（常駐・同期）と `dbus` / `xwm` / `generate` / `xdg-open` / `git-credential-subspace` の各モード。dbus モードは別プロセスでオンデマンド |

**責務分離（観測 / 認可 / 実行）:**

| 操作 | 観測 | 認可 | 実行 |
| --- | --- | --- | --- |
| 起動・停止・状態遷移 | CLI | daemon（Polkit・所有者照合） | daemon |
| 長時間処理（pull / provision / new / export / import） | CLI（進捗購読） | daemon | daemon（ジョブ。CLI 切断 = 取消） |
| bind 追加・削除（稼働中含む） | CLI | daemon（ポリシー） | daemon（leader の mount ns へ入り `move_mount`） |
| Wayland / PipeWire / SSH の待受 | bridge | daemon が `host/` 作成と所有者を保証 | bridge（自ら listen） |
| `direct` Wayland の再接続 | bridge（inotify） | daemon | daemon（ホスト mount ns で bind。`host/` への伝播で反映） |
| ゲスト内 exec・PTY・cgroup | agent | agent（`SO_PEERCRED`） | agent |
| `run -u root` | CLI | daemon（Polkit） | daemon（machined の `OpenMachineShell`。PTY を CLI へ中継） |
| 残骸回収 | daemon | daemon | daemon |

### 3.2 Cargo Workspace

```text
subspace/
├─ AGENTS.md             # 実装者（人・AI）向けの規約
├─ crates/
│  ├─ subspace-proto/    # IPC 型・フレーム・版交渉・エラー型
│  ├─ subspace-config/   # machine.toml / policy.toml / config.toml スキーマ・移行・実効値算出
│  ├─ subspace-store/    # btrfs ioctl、OCI 取得・展開、署名検証、provision、unit プロパティ構築（daemon のみ依存）
│  ├─ subspace-cli/      # bin: subspace（proto・config のみ依存。tokio / zbus を含めない）
│  ├─ subspace-daemon/   # bin: subspaced（tokio + zbus）
│  ├─ subspace-bridge/   # tokio + zbus + wayland-client
│  └─ subspace-agent/    # musl、tokio 非依存
├─ data/                 # systemd unit、polkit、guest 注入ファイル、provision レシピ、images.toml、compat.toml、trust/、schemas/（JSON Schema。§16）
├─ docs/                 # quickstart / daily / restore / security、man ページ元
├─ bench/                # 測定スクリプト、基準環境定義（§13）
└─ tests/{security,vm-integration,gui-e2e}/
```

| 領域 | 採用 |
| --- | --- |
| 言語 | Rust（Edition 2024） |
| システムコール | `rustix`（`openat2`、`SCM_RIGHTS`、`pidfd`、`clone3`、`open_tree` / `move_mount`、btrfs ioctl） |
| パス境界 | `cap-std` / `openat2(RESOLVE_BENEATH \| RESOLVE_NO_SYMLINKS)`。ゲスト root 内の解決は `RESOLVE_IN_ROOT` |
| 非同期 | `tokio`（daemon・bridge のみ） |
| D-Bus | `zbus`（`systemd1`、`machine1`、`PolicyKit1`、Notifications、Portal） |
| Wayland | `wayland-client` + `wayland-protocols`（`staging`） |
| OCI・署名 | `oci-client`、`oci-spec`、`tar`、`zstd`、`sha2`、cosign / Sigstore バンドル検証（信頼ルートは同梱） |
| CLI・設定 | `clap`（`clap_complete`、`clap_mangen`）、`serde`（`deny_unknown_fields`）、`toml`、`serde_json`、`url` |
| ログ | `tracing` + `tracing-journald` |

サプライチェーン: `cargo-deny`・`cargo-vet`、`Cargo.lock` 固定、リリースは再現可能ビルド。C 依存なしの要件は CLI と agent に限る。

### 3.3 信頼境界と実効権限

| 主体 | モデル |
| --- | --- |
| ホストの一般ユーザー | 信頼する。ホスト全体に波及する操作は Polkit で認証 |
| `subspaced` | 任意のシェル文字列・未検証パスを受け取らない |
| `subspace-bridge` | 所有者権限。機能単位のソケット・要求のみ中継。マウント権限なし |
| ゲスト一般ユーザー | 公開された bind・ソケット・デバイスの範囲でのみ作用 |
| ゲストが供給するもの（ソケット・fd・端末出力・`.desktop`・通知） | **非信頼。** 型と内容を検証してから扱う（§6.4、§8.2） |

| 資源 | `integrated`（`PrivateUsers=identity`） | `isolated`（`pick` + `map` ＝ idmapped mount） |
| --- | --- | --- |
| UID/GID | ホストと同一番号（**UID 隔離なし**） | 65536 単位で動的割当（隔離あり） |
| ゲスト root | ホスト root と同一番号。capability は userns 内に限定。bind 領域内のホスト uid 0 所有物には作用し得る（bind は `nosuid,nodev` のため、setuid-root ファイルやデバイスノードを作ってもホストでは機能しない） | 仮想 root。ホストの UID と衝突しない |
| bind 領域の所有 | 直接 | `idmap` により、ゲスト一般ユーザー = ホスト所有者として読み書き |
| ホストソケット | `host/` ディレクトリのみ | 同左（idmapped bind） |
| デバイス | ホスト GID の補助グループ経由で全クラス | world-accessible な render node と `fuse` のみ |
| ゲスト内 root 操作の認可 | 管理者 | 所有者（仮想 root のためホストへの権限がない） |
| 想定ワークロード | 信頼済み（Steam・IDE・自作コード） | 未信頼寄り（CLI・Web / バックエンド開発）。**悪意あるコードの実行には使わない** |

**プロファイル選択の指針（ドキュメント・作成時概要・`info` で同一の文言を使う）:**

| 実行するコード | 推奨 |
| --- | --- |
| 自分が書いた・信頼できるコード、Steam・IDE・GPU 開発 | `integrated` |
| 第三者のライブラリ・ツールを含むが悪意は想定しない CLI / Web 開発 | `isolated` |
| 悪意が想定されるコード・マルウェア解析 | どちらも不適。VM を使う（将来の `vm` プロファイル、§14） |

`integrated` は未信頼コードの安全な実行手段ではない。どちらのプロファイルも VM 相当の境界ではない。作成時と `info` には、UID 隔離の有無、ゲスト root の実効的な意味、公開中の資源を明示する（§12.2）。

### 3.4 通信の分類

「外部通信」は次の 3 区分に分けて定義する。

| 区分 | 通信 | 宛先 | 契機 | 制御 |
| --- | --- | --- | --- | --- |
| A. Subspace 自身の制御通信 | OCI イメージ・署名・バンドルの取得 | `policy.toml` の `[images].registries`（およびミラー）のみ | `image pull` / `new` の実行時のみ | 宛先をポリシーで制限。自動実行なし |
| | provision 中のパッケージ取得 | ベースイメージのパッケージマネージャ設定の配布元（ミラー指定可） | provision 時のみ | Subspace は宛先をフィルタしない。ディストロ公式の署名検証に従う |
| | 上記以外 | なし | — | 更新確認・テレメトリ・クラッシュ報告・ライセンス確認・アカウント認証は存在しない |
| B. ホスト連携 | UDS・D-Bus・Wayland・PipeWire | ホストのローカル資源のみ | 常時 | ネットワーク通信ではない。機能単位の公開（§10） |
| C. ゲスト内ワークロードの通信 | Git・SSH・Web・パッケージ更新など、ゲスト内プロセスの全通信 | 任意 | ゲストの操作 | **Subspace は宛先を制限しない。** ユーザーと同じ到達性（LAN・リンクローカル・クラウドメタデータ等を含む）をもつ。公開範囲は §11.4 |

区分 A を制限しても区分 C は制限されない。ゲストからのアウトバウンド通信を制限する機能は本仕様に含まない（§14 M6）。

### 3.5 既知のリスクと利用者の責任

仕様上の境界を越えて残るリスクを、警告表示と `doctor` の対象にする。

| リスク | 内容 | 緩和・案内 |
| --- | --- | --- |
| 共有カーネル | ゲストのカーネル攻撃面（userns、DRM ioctl 等）はホストと同一 | 悪意あるコードには使わない（§3.3） |
| bind 領域経由のホスト側実行 | 書き込み可能な bind 領域では、ゲストが `.git/hooks`、`.git/config`、`.envrc`、`Makefile`、IDE のタスク設定を書き換え、ホスト側のツールが後で実行し得る。ゲストが作った symlink をホストのツールが辿る恐れもある | 信頼できないコードを扱うマシンは `--ro` または専用ディレクトリを使う。rw bind 時に初回のみこのリスクを表示し、`info` に rw bind を一覧する |
| GPU・デバイス | `gpu` はドライバの攻撃面を、`input` は全入力イベント（キーロガー相当）を、`uinput` は入力注入を許す | クラスごとに別の Polkit Action（§6.2）、`info` に表示 |
| ネットワーク | ゲストはホストと同じ LAN・リンクローカルへ到達できる。`host_access` はホスト loopback のサービスを晒す。`host` モードは全ポートと抽象 UNIX ソケットを露出 | 既定で最小公開。`info` / `ports` / `doctor` で可視化 |
| Xwayland 内の隔離なし | ゲスト内の X11 アプリは相互に入力・画面を観測できる | §10.1 |
| クリップボード・DnD | Wayland のフォーカス規則に従い、フォーカス中のゲストアプリはホストのクリップボードを読める | §10.6 |
| アーカイブの機密 | `export` の出力は HOME 内の鍵・トークンを含み得る。既定では暗号化しない | 警告表示、`--encrypt` を提供（§9.5） |
| 発行元を確認できないイメージ・provision | 取得物を root で provision するため、上流の信頼がホストの信頼になる | §9.1 |
| 通知・URL の濫用 | ゲストが偽の通知や大量の URL 起動を行い得る | サニタイズ・レート制限（§6.4） |
| ssh agent | 公開中はロード済みの全鍵で署名できる | `ssh-add -c` を推奨（§10.4） |
| ゲストが供給する fd・端末出力 | `integrated` ではゲストが同一 UID で `agent.sock` を偽装でき、渡された端末 fd や PTY 出力でホストの端末を操作され得る | ホストの端末 fd を直接渡さない。受け取る fd の型を検証する。端末への問い合わせ応答系シーケンスを遮断する（§8.2） |
| setuid・デバイスノード | `integrated` のゲスト root は rw bind 領域に setuid-root ファイルを作れる | bind は常に `nosuid,nodev`（§6.4） |
| `audio = "full"` | 通常の PipeWire ソケットの共有であり、マイクに限らず他アプリの音声・カメラ・画面キャプチャのノードにも接続し得る | `audio.record` の認可文言で明示（§6.2、§10.2） |
| URL 経由のファイル添付 | `mailto:` の `attach=` などでメーラがホストのファイルを添付し得る | 許可するクエリを限定（§6.4） |


---

# Subspace 仕様書 — ファイル配置と設定

> **節:** §4 §5　**決めること:** ファイル配置と権限・設定ファイルのスキーマ・資源既定値　**関連クレート:** subspace-config　**マイルストーン:** M1〜M2  
> 記法・用語・正本の対応: `00-index.md`

## 4. ファイル配置

```text
# ホスト（パッケージ）
/usr/bin/subspace   /usr/libexec/subspace/subspaced
/usr/lib/subspace/guest/                  # ゲストへ ro bind（agent・shim・systemd 断片・share/）
/usr/lib/systemd/system/{subspaced.socket,subspaced.service}
/usr/lib/systemd/user/subspace-bridge@.service
/usr/share/polkit-1/actions/<id>.policy
/usr/share/subspace/{images.toml,compat.toml,provision/,recipes/,trust/}   # イメージ参照・互換性表・provision・レシピ・署名信頼ルート
/usr/share/man/man1/subspace*.1  /usr/share/{bash-completion,zsh,fish}/…   # man ページ・シェル補完

# ホスト（設定）
/etc/subspace/policy.toml  /etc/subspace/policy.d/*.toml   # 管理者ポリシー
~/.config/subspace/{config.toml,trusted.toml,recipes/}     # ユーザー設定・.subspace 信頼リスト・ユーザーレシピ（ローカルファイルのみ）

# ホスト（状態） ※ btrfs（ネイティブまたはループバック）
/var/lib/subspace/
  ├─ images/
  │    ├─ .blobs/sha256/<digest>              # OCI blob キャッシュ（検証済み・内容アドレス）
  │    ├─ upstream-<name>-<digest12>/         # 展開済み上流 rootfs（RO subvolume）
  │    ├─ <name>-<key12>/                     # ベースイメージ（RO subvolume）+ image.json（由来・導入パッケージ一覧）
  │    └─ *.partial/                          # 作成途中（通常の名前では現れない）
  ├─ machines/u<uid>/<m>/                     # 完成したマシンのみ（作成途中は <m>.partial）。root 所有 0700 + 所有者 uid への ACL r-x
  │    ├─ machine.toml                        # 定義（Single Source of Truth。daemon のみ書き込み）
  │    ├─ rootfs/   home/                     # subvolume
  │    └─ snapshots/<snap>/{rootfs,home}/     # RO subvolume + meta.json
  └─ retained/<id>/{home, meta.json}          # rm --keep-home で保持した HOME
/var/lib/subspace.img                         # ループバック時のみ（sparse）

# ホスト（実行時）
/run/subspace/subspaced.sock
/run/subspace/<uid>/<m>/                      # root:root 0700 + 所有者 uid への ACL（--x。一覧不可）
  ├─ state                                    # 状態機械の現在値（daemon のみ書き込み。root 0600 + 所有者 uid への ACL r--）
  ├─ boot/boot.json                           # ゲストの generator が読む起動パラメータ（root 所有。ゲストへ ro bind）
  ├─ ctl/agent.sock                           # ctl/ は所有者 uid:gid 0700。agent.sock は 0666（ディレクトリで保護、ピアは SO_PEERCRED で検証）。ゲストへ rw bind
  ├─ host/{wayland-0, pipewire-0, portal.sock, ssh-agent.sock}   # host/ は所有者 uid:gid 0700。bridge が listen。ゲストへ ro bind
  ├─ gpu-driver/                              # NVIDIA CDI 投影先（root 所有。ro bind）
  ├─ hosts                                    # 生成 /etc/hosts（root 所有。ro bind）
  └─ netns                                    # pasta 用 netns（root 所有）

# ゲスト（nspawn がマウント）
/run/subspace/{guest,boot,ctl,host}           # ctl のみ rw bind。guest・boot・host は ro bind（ソケットへの connect は ro でも可能）
```

- 内部識別子 `u<uid>/<m>` により、マシン名は同一ホストの複数ユーザーで重複できる。`ls` は呼び出しユーザーのマシンのみを表示し、管理者は `--all-users` で全件を参照する。
- `machine.toml` は一時ファイルへ書き `fsync` した後に `rename` で置換する（途中で破損しない）。
- **ストア・ランタイムの権限（正本）:**
  - `/var/lib/subspace`・`images/` は root 所有 0755（機密を含まない共有・読み取り専用）。`machines/` は root 所有 0711。
  - `machines/u<uid>/`・`<m>/`・`snapshots/`・`retained/<id>/` は root 所有 0700 + 所有者 uid への ACL（r-x）。`machine.toml` は root 所有 0600 + 所有者 uid への ACL（r--）。他ユーザーはマシンの存在を知り得ない。
  - `rootfs/` は root 所有 0755。`home/` の所有はプロファイルの ID モデルに従う（§3.3）。
  - CLI は ACL により `machine.toml` と名前一覧を daemon なしで読める（補完・Warm Path 用）。書き込みは常に daemon。
  - `/run/subspace/<uid>/<m>/` の root 書き込みは root 所有ディレクトリ内に限る。ユーザー所有の `ctl/` `host/` へ root が書くのは §6.4(13) の規則に限る。

## 5. 設定モデル

### 5.1 `machine.toml`

省略したキーは各行のコメントに示す既定値になる。空文字は無効値（スキーマエラー）。実際に適用される値は `info` と `config get` で確認する（§5.5）。

```toml
schema  = 1
name    = "dev"
owner   = { uid = 1000, gid = 1000, user = "alice" }
profile = "integrated"            # "integrated" | "isolated"（既定なし。作成時に必須。変更不可）
autostart = "never"               # "never" | "login"（ホストのグラフィカルログイン時に起動）
auto_stop = "never"               # "never" | "idle:<期間>"（例: "idle:15m"）。idle の定義は §8.5

[image]
name = "ubuntu:24.04"
base = "ubuntu-24.04-<key12>"     # 使用したローカルベースイメージ（upstream digest と provision digest を image.json に記録）

[network]
mode        = "pasta"             # "pasta" | "host"
expose      = []                  # ループバック以外へ公開するポート。例: ["tcp:8080"]。省略時は公開なし
host_access = []                  # ゲストからホストの loopback へ到達を許可するポート。例: ["tcp:5432"]。省略時は到達不可

[devices]
classes    = ["gpu"]              # gpu | fuse | kvm | input | uinput | usb。省略時: integrated = ["gpu"]、isolated = []
gpu_driver = "auto"               # auto | guest | host-cdi

[resources]                       # 型・単位・既定値・許容範囲は §5.2
memory_max  = "75%"
memory_high = "90%"               # memory_max に対する割合の既定
swap_max    = "0"
cpus        = "all"
cpu_weight  = 100
tasks_max   = 32768
shm_size    = "auto"          # auto = min(4G, 実効 memory_max × 25%)。サイズ指定も可（§5.2）
disk_max    = "none"
rtprio      = 0

[[bind]]
src   = "/home/alice/work"
dst   = "/home/alice/work"        # 省略時は src
ro    = false                     # [[bind]] に記録するのは always の bind のみ。once は記録しない（§7.3）

[integration]
wayland        = "security-context"   # "security-context" | "direct" | "off"
x11            = true
audio          = "playback"           # "off" | "playback" | "full"（full は PipeWire 全体への接続で、録音を含む）
portal         = true                 # 通知・OpenURI・Settings
export_apps    = true
ssh_agent      = false
git_credential = []                   # 許可ホスト。例: ["github.com"]
ime            = "wayland"            # "wayland" | "fcitx5" | "ibus" | "off"
url_schemes    = ["http", "https", "mailto"]

[env]
pass = ["EDITOR", "VISUAL"]
set  = {}

[[link]]                          # `link` が作ったホスト側の入口（§7.1）
kind   = "cmd"                    # "cmd"（ホストのコマンド shim）| "handler"（URI スキームの受け口）
name   = "node"                   # cmd: ホスト側のコマンド名 / handler: URI スキーム
target = "node"                   # cmd: ゲスト内のコマンド / handler: ゲストのアプリ ID

[[grant]]                         # 付与済みの権限の記録（daemon のみ書き込み。`info` が表示する）
action = "git-credential.grant"   # §6.2 の Action ID（<id> 接頭辞を除く）
target = "github.com"             # 対象（ポート・ホスト・パス・イメージ参照）。対象がなければ省略
by     = "alice"                  # 認可したユーザー
at     = "2026-09-01T10:00:00Z"
```

- `machine.toml` は root 所有で、変更は daemon のみが行う（`config set` / `device add` / `bind` 等）。権限が増える変更は、その差分に対応する Polkit Action で認可する（§6.2）。
- 起動時、daemon が `machine.toml` と実効値から transient unit のプロパティ（`ExecStart`・`DeviceAllow`・`MemoryMax`・`MemoryHigh`・`MemorySwapMax`・`TasksMax` 等）を構築する。固定部は `Type=notify`、`Delegate=yes`、`KillMode=mixed`、`Slice=machine.slice`、`DevicePolicy=closed`、`OOMScoreAdjust=300`（ホストのデスクトップより先にゲストが OOM の対象になる）、`Before=` によるストア・ネットワークより先の停止順序、`RequiresMountsFor=/var/lib/subspace`。
- **スキーマ移行:** `schema` は整数。古い版は daemon が自動変換する（変換前に `.bak` を保存）。未知のキーと新しすぎる `schema` はエラー（権限を暗黙に変えない）。
- `profile` は作成後に変更できない。別プロファイルへ移すには `clone <src> <dst> --profile <p>` で複製する（必要な権限は §6.2 の差分認可に従う）。
- ゲストユーザーの UID / GID は作成時のホスト所有者に固定し、以後のホスト側の UID 変更には追従しない。`clone` は同一ユーザー内に限る。別ホスト・別 UID への `import` の扱いは §9.5。
- `[[grant]]` は daemon のみが書く。`import` したアーカイブ内の `[[grant]]` は取り込まない（§9.5）。ホスト GID と同値の補助グループのみ起動ごとに同期する（§9.2）。

### 5.2 リソース制限の既定値

| 項目 | 型・単位 | 省略時の値 | 許容範囲・検証 | 選定理由 |
| --- | --- | --- | --- | --- |
| `memory_max` | サイズ（`8G`）/ 割合（`75%`）/ `none` | 起動時のホスト `MemTotal` の 75%（起動ごとに再計算） | 256M 以上。`none` は `doctor` が警告 | ホストのデスクトップ・他マシンに最低限を残す |
| `memory_high` | 同上 | `memory_max` の 90%（`memory_max = none` なら未設定） | `memory_max` 以下 | OOM の前にスロットリングして応答性を保つ |
| `swap_max` | サイズ / `0` / `none` | `0` | — | ゲストがホストの swap を使い尽くしてホストを劣化させない。許す場合は `none` |
| `cpus` | 数値（`4`、`1.5`）/ `all` | `all`（`CPUQuota` なし） | 1 以上、ホスト論理 CPU 数以下 | 全コアを使え、`cpu_weight` で公平に分配する |
| `cpu_weight` | 整数 | `100`（systemd 既定。ホストのユーザーセッションと同等） | 1〜10000 | ビルド中でもデスクトップの操作感を維持する |
| `tasks_max` | 整数 / 割合 / `none` | `min(32768, kernel.pid_max × 50%)` | 512 以上 | ブラウザ・IDE・Wine の実利用（数千）に余裕を持たせつつ、fork bomb がホストの PID 空間を枯渇させない上限 |
| `shm_size` | サイズ / `auto` | `auto` = `min(4G, 実効 memory_max × 25%)` | 実効 `memory_max` の 50% 以下（超過はエラー） | tmpfs は cgroup のメモリとして課金される。過大設定でメモリ上限を実質無効化させない |
| `disk_max` | サイズ / `none` | `none` | btrfs qgroup（simple quota）。snapshot の排他使用量を含む | ストア全体の ENOSPC 対策は §9.3 |
| `rtprio` | 0〜99 | `0`（リアルタイム優先度なし） | — | 暴走した RT スレッドによるホストの固まりを避ける。Wine / Proton で必要なら明示 |

- `gpu` クラスが有効なとき、`LimitNOFILE=1048576` を設定する（Wine / Proton 向け）。それ以外は systemd の既定。
- 各ポリシー上限（`policy.toml` の `[limits]`）は machine.toml の値より優先する。
- 割合の基準・最終的な適用値は起動時に算出し、`info` に実効値（例: `memory_max = 75% → 11.9 GiB`）を表示する。ホストの空きメモリ不足が予見される場合（稼働中マシンの `memory_max` 合計がホスト物理メモリ − `host_reserve_memory` を超える）、`start` は警告を表示し、`doctor` が報告する。

### 5.3 `policy.toml`

管理者ポリシーは `/etc/subspace/policy.toml` と `/etc/subspace/policy.d/*.toml`（辞書順）で構成する。ファイルは root 所有かつ group / other に書き込み権がないもののみ有効（それ以外は daemon が起動を拒否して理由を示す）。スカラーは後勝ち、`deny*` 系リストは和集合、`allow*` 系リストは後勝ちの置換。**`deny` は常に `allow` に優先する。** ユーザー設定（`config.toml`）は管理者ポリシーを緩められない。

```toml
[profiles]
integrated = true
isolated   = true

[bind]
allow_roots  = ["~", "/mnt", "/media", "/srv", "/run/media"]
allow_hidden = []                           # 例: ["~/.cargo"]（管理者が常時許可する dot パス）
deny         = ["/etc", "/boot", "/proc", "/sys", "/dev", "/var", "/usr", "/root", "/run/user", "/run/subspace", "/run/systemd", "/run/dbus", "/run/udev", "/run/lock"]   # /run は丸ごと拒否しない（/run/media を許可するため）
deny_exact   = ["/", "~"]
# 内蔵の常時拒否（上書き不可）: ~/.ssh ~/.gnupg ~/.password-store ~/.aws ~/.azure ~/.kube
#   ~/.config/gcloud ~/.config/subspace ~/.local/share/keyrings ~/.local/share/applications ~/.config/autostart

[open]
schemes    = ["http", "https", "mailto"]
rate_limit = "10/min"                       # ゲストからの URI / ファイル起動の上限

[images]
registries = ["docker.io", "registry.fedoraproject.org", "quay.io", "public.ecr.aws"]   # 取得を許可するレジストリ
mirrors    = {}                                                                          # 例: { "docker.io" = "mirror.example.com/dockerhub" }
verify     = "required"                     # "required"（既定）| "strict" | "off"
max_age    = "90d"                          # これより古いベースを使う new は警告を表示

[network]
allow_host_mode     = true                  # false で network host を禁止
allow_expose        = true
allow_host_access   = true                  # false で host_access を禁止

[devices]
allow = ["gpu", "fuse", "kvm", "input", "uinput", "usb"]

[limits]
machines_per_user   = 16
memory_max_per_machine = ""                 # 例: "16G"。省略時は上限なし
tasks_max_ceiling   = ""
host_reserve_memory = "2G"
```

- `verify`: `required` = 署名検証に失敗したら停止、署名も pin も成立しないイメージは利用者の明示同意が必要（§9.1）。`strict` = 発行元を確認できないイメージを一切拒否。`off` = 発行元の確認を行わない（digest 検証のみ。管理者の明示設定でのみ可能で、`doctor` が警告する）。
- 読み込み時の検査: `allow_roots` / `allow_hidden` の要素が `deny` または内蔵の常時拒否の配下にある場合は、ポリシー全体をエラーにして理由を示す（到達不能な許可を残さない）。
- 拒否時のメッセージには、拒否理由と、例外設定の手順（例: `allow_hidden` の追加先ファイル、または管理者認可による一回限りの例外）を含める。

### 5.4 `config.toml`（ユーザー設定）

```toml
default_machine = "dev"         # マシン解決の最終フォールバック（§7.2）
default_profile = ""            # 利用者が明示設定した場合のみ new で --profile を省略可
locale_policy   = "host"
[ui]
color    = "auto"               # auto | always | never
progress = "auto"               # auto | plain | json | quiet
```

`~/.config/subspace/trusted.toml` は `.subspace` ファイルを信頼したディレクトリの対応表（§7.2）。`subspace use` が更新する。

### 5.5 設定の適用タイミングと実効値

設定変更は、反映のタイミングを次のとおり区別し、`info` に `pending-restart` として未反映の差分を表示する。

| 区分 | 項目 | タイミング |
| --- | --- | --- |
| 即時 | `resources.*`（systemd の動的プロパティ）、`bind` / `unbind`、`auto_stop`、`autostart`、`integration.url_schemes` / `git_credential` / `export_apps` | 実行中のマシンへ即時反映 |
| 再起動時 | `network.*`、`devices.*`、`integration.wayland` / `x11` / `audio` / `ime` / `portal` / `ssh_agent`、`env` | `restart` で反映 |
| 変更不可 | `profile`、`name`（`rename` を使う）、`owner` | — |

- **権限の取り消し**（`device rm`、`unbind`、`ssh_agent = false` 等）は認可を要さず、設定へは即時反映する。既に開かれたデバイスの fd・確立済みの接続は再起動まで有効なため、実行中の場合は `pending-restart` として表示する。
- `config get <key>` は実効値と由来を表示する（由来: `default` / `machine.toml` / `policy` / `profile`）。`config get --all` で全項目を一覧する。
  ```text
  memory_max  75% → 11.9 GiB   (default)
  tasks_max   8192             (machine.toml)
  classes     ["gpu"]          (profile: integrated)
  ```
- `config set` は変更前に、権限が増える差分とその認可（§6.2）を表示する。`--dry-run` で予行できる。


---

# Subspace 仕様書 — プロファイルと権限

> **節:** §6　**決めること:** プロファイル・Polkit Action・認可マトリクス・監査・境界防御　**関連クレート:** subspace-daemon　**マイルストーン:** M1〜M5  
> 記法・用語・正本の対応: `00-index.md`

## 6. プロファイルと権限

### 6.1 プロファイル

| 項目 | `integrated` | `isolated` |
| --- | --- | --- |
| 想定 | GUI、Steam、IDE、GPU 開発（信頼済みワークロード） | CLI、Web / バックエンド開発（悪意あるコードは対象外） |
| User namespace | `PrivateUsers=identity` | `pick` + `--private-users-ownership=map`（idmapped mount。`chown` へのフォールバックなし） |
| ゲスト root | ホストと同一番号、capability は userns 内 | 非特権 userns 内の仮想 root |
| bind | 直接（`nosuid,nodev`） | `idmap` 付き（`nosuid,nodev`） |
| ネットワーク既定 | `pasta` | `pasta` |
| デバイス（利用可） | `gpu` `fuse` `kvm` `input` `uinput` `usb` | `gpu`（render node が world-accessible の場合）、`fuse` |
| デバイス（既定） | `gpu` | なし |
| 作成時認証 | 管理者（`auth_admin_keep`） | 所有者（`auth_self`） |

- 作成時の概要表示（`new`・`clone`）は、プロファイル名だけでなく、UID 隔離の有無、ゲスト root の実効的な意味、ホストと共有されるもの（bind・デバイス・ソケット）、想定用途を表示してから確認を求める。
- 要件を満たせない環境（userns 不可、idmapped mount 不可など）では、いずれのプロファイルも作成・起動に失敗し、理由と対処を示す。`isolated` で idmapped mount が使えない場合に `chown` 方式へ切り替える動作は存在しない。`doctor` は、ストアの FS・カーネルで必要な機能が利用できるかを事前に検査し、`start` 時に最小のプローブ（一時マウントに対する `mount_setattr`）を行って不一致を検出する。

### 6.2 Polkit

権限は**権限の種類ごとに分割した Action** で、**追加する差分ごとに**認可する。一つの Action の承認は他の Action の許可を意味しない。認可済みの権限で再起動する際の認証は不要。

**Action 一覧**（`<id>` を接頭辞とする）:

| Action ID | 対象操作 | 認可 | 承認の再利用 | 承認画面に表示する影響 |
| --- | --- | --- | --- | --- |
| `store.setup` | `setup`（ストア作成、ループバック作成、systemd 有効化） | 管理者 | なし | 「Subspace の保存領域を作成します（サイズ・場所）。ホストのディスク領域を使用します」 |
| `image.provision` | 発行元を確認できたイメージ（署名または pin）の provision | 管理者 | 同一 Action に限り 5 分（`auth_admin_keep`） | 「<イメージ> を取得し、パッケージ導入スクリプトを管理者権限で実行します。発行元: <署名者または pin>」 |
| `image.provision-unsigned` | 発行元を確認できないイメージの provision | 管理者 | なし | 「発行元を確認できないイメージ <参照> (<digest>) のスクリプトを管理者権限で実行します」 |
| `machine.create-integrated` | `new` / `clone`（integrated） | 管理者 | 同一 Action に限り 5 分 | 「ホストと同じユーザー番号で動く環境を作成します（ユーザー隔離なし）」 |
| `machine.create-isolated` | `new` / `clone`（isolated） | 所有者 | なし | 「ユーザー隔離付きの環境を作成します」 |
| `machine.root-exec-integrated` | `run -u root`（integrated） | 管理者 | 同一 Action に限り 5 分 | 「<マシン> 内で root として実行します。ホストと同じ番号の root で、bind した領域の root 所有ファイルに作用し得ます」 |
| `machine.root-exec-isolated` | `run -u root`（isolated） | 所有者 | なし | 「<マシン> 内の仮想 root として実行します」 |
| `recipe.apply-integrated` | `recipe apply`（integrated） | 管理者 | なし | 「レシピ <名前> のスクリプトを <マシン> 内で root として実行します」 |
| `recipe.apply-isolated` | `recipe apply`（isolated） | 所有者 | なし | 同上（仮想 root） |
| `device.input` | `device add input` | 管理者 | なし | 「ホストのすべてのキーボード・マウス・ゲームパッド入力を読み取れるようになります（パスワード入力を含む）」 |
| `device.uinput` | `device add uinput` | 管理者 | なし | 「ホストへキー入力・マウス操作を注入できるようになります」 |
| `device.usb` | `device add usb` | 管理者 | なし | 「ホストの USB デバイスとシリアルポートへ直接アクセスできるようになります」 |
| `network.host` | `network host` | 管理者 | なし | 「ホストのネットワークを共有します。ホストの全ポートと抽象 UNIX ソケットに到達できます」 |
| `network.host-access` | `host_access` へポート追加（個別ポート） | 所有者 | なし | 「ゲストからホストの loopback ポート <n> に接続できるようになります」 |
| `network.host-access-all` | `host_access = ["all"]` | 管理者 | なし | 「ゲストからホストの loopback 上の全サービスに接続できるようになります」 |
| `network.expose` | `expose` へポート追加 | 管理者 | なし | 「ポート <n> を LAN などの外部インターフェースへ公開します」 |
| `audio.record` | `audio = "full"` | 管理者 | なし | 「<マシン> がホストの PipeWire へ制限なしで接続できるようになります（マイク・録音デバイスのほか、他のアプリの音声・カメラ・画面キャプチャのノードを含みます）」 |
| `wayland.direct` | `wayland = "direct"` | 管理者 | なし | 「ホストのデスクトップへの制限なしの接続を許可します（画面・入力の取得が可能になり得ます）」 |
| `ssh-agent.use` | `ssh_agent = true` | 管理者 | なし | 「ホストの SSH 鍵（ロード済みの全鍵）で署名できるようになります」 |
| `git-credential.grant` | `git_credential` へホスト追加 | 管理者 | なし（ホストごと） | 「<ホスト> の保存済み Git 資格情報を <マシン> が使用できるようになります」 |
| `bind.hidden-path` | ドット付きパスの bind（policy の `allow_hidden` 外） | 管理者 | なし（パスごと） | 「ドットで始まるパス <path> をゲストへ公開します（設定・資格情報を含み得ます）」 |

- 上表に無い操作（`start` / `stop` / `restart` / `run`（一般ユーザー）/ `snapshot` / `rm` / `export` / `device add gpu / fuse / kvm`、ポリシー内の `bind`）は、**所有者 UID の照合のみ**で認証を求めない。
- `_keep` の再利用は、同一 Action・同一の Polkit subject に限る。daemon は呼び出し元の `unix-process` subject で認可を問い合わせるため、再利用は同一 CLI プロセス内（`new` の複数段階など）が基本である。別々の CLI 起動をまたぐ再利用が成立するかは〔M0〕で検証し、成立しない場合は、root 作業を続けるために `run -u root -t <m>` の対話シェルを使う運用を docs に記す。権限が異なる Action 間では再利用されない。複数の権限を同時に追加する場合（`new --device input`、`import`、`clone`）は、要求を一覧表示し、**権限ごとに**認可を要求する。拒否された権限は付与せず、操作を続行するか中止するかを確認する。
- `import` と `clone` で引き継がれる権限は、新規付与と同じ扱いで差分認可する（アーカイブや複製元に記録された権限は自動的には有効にならない）。
- 認可は「呼び出し元の識別（`SO_PEERPIDFD` で得た pidfd から構築した Polkit の `unix-process` 主体）」と「承認する差分（機械可読な差分ハッシュ）」に束縛し、daemon は承認された差分のみを適用する。適用直前に再検証する。
- 認証エージェントがない端末（SSH など）では、CLI が `pkttyagent` を起動して端末で認証する。非対話（認証手段なし）では終了コード 3 で失敗し、必要な Action と手順を表示する。
- 承認画面（Polkit のメッセージ）には上表の影響文を使い、`details` にマシン名・対象（ポート・ホスト・パス・イメージ参照）を渡す。メッセージは翻訳可能な文字列として管理する。

### 6.3 監査ログ

daemon は次の事象を journald に構造化フィールド付きで記録する（コマンドの引数や環境変数は記録しない。秘密情報を含み得るため）: 認可の成否（Action、マシン、呼び出しユーザー、差分）、権限の付与・取り消し、bind の追加・削除、`run -u root` の開始、`export` / `import` / `rm` / `restore` の実行、イメージの受け入れ（署名状態・digest）。`subspace logs --audit [<m>]`（所有者）と `journalctl SUBSPACE_EVENT=…` で参照する。権限の付与は `machine.toml` の `[[grant]]`（§5.1）にも残り、`info` が表示する。

### 6.4 境界防御

1. **bind 元の検証:** CLI が呼び出し元権限で `openat2(O_PATH\|O_DIRECTORY, RESOLVE_NO_SYMLINKS\|RESOLVE_NO_MAGICLINKS)` を行い、fd を `SCM_RIGHTS` で daemon へ渡す。daemon は `fstat`（所有者・ディレクトリ）と正規パスを `policy.toml` と照合する。root 所有のパスは拒否する。ドット付きパスの判定は、bind するパス自体の各構成要素に対して行い（bind したディレクトリ内部の内容は対象外）、`allow_hidden` に無ければ `bind.hidden-path` の認可を要求する。内蔵の常時拒否パスは例外化できない。
2. **適用の固定:** 検証した fd から `open_tree(OPEN_TREE_CLONE)` で detached mount を取得し、`move_mount` で適用する。稼働中の追加・削除は daemon が leader の mount ns へ入って行う。起動時は nspawn が `/proc/<pid>/fd/<N>` source を保持するかを〔M0〕で検証し、不可なら起動直後に同方式で適用する。`norbind` を既定とする。bind はすべて `nosuid,nodev` を付けて適用する（`mount_setattr`）。
3. **bind 先（dst）の検証:** 絶対パス・正規化済みであること（`..`・NUL・制御文字は拒否）。`policy.toml` の `allow_roots` / `deny` を src と同様に適用し、`/run/subspace`、`/proc`、`/sys`、`/dev`、`/usr`、`/etc` 配下は不可。解決は rootfs の fd に対する `openat2(RESOLVE_IN_ROOT\|RESOLVE_NO_MAGICLINKS)`、最終要素が symlink なら拒否する。未存在のマウントポイントは daemon が空ディレクトリとして作成する。
4. **ストア操作:** `/var/lib/subspace` 配下の書き込み・展開・削除は `cap-std` の `Dir` ハンドル経由に限る。展開・取り込みには総容量・エントリ数・展開比の上限を設ける（展開爆弾対策）。
5. **`.desktop` サニタイズ:** 名前・アイコン・カテゴリ・MIME のみ抽出し制御文字を除去。`Exec` `TryExec` `DBusActivatable` は破棄し、`Exec=/usr/bin/subspace launch <m> <app-id> %U` を出力する。
6. **Git 認証:** `get` のみ中継。許可判定は URL をパースして行い、https スキームのみ、ホストは小文字化・IDNA 正規化後に完全一致、ポートは許可リストの指定（未指定は 443）と一致、userinfo 付きは拒否、リダイレクトは辿らない。`store` / `erase` は拒否。
7. **ピア識別:** UDS のピアは `SO_PEERCRED` と `SO_PEERPIDFD` で検証する。`isolated` では、ホスト上で見える UID（マップ後）がそのマシンに割り当てた範囲内かを照合する。
8. **ディレクトリ単位のアクセス制御:** `/run/subspace/<uid>/<m>` は所有者 0700。ゲスト内で作られるソケットは 0666 とし、到達性はディレクトリ権限（`isolated` では idmapped bind）で制御する。
9. **通知の保護:** bridge は通知を受け取る際、本文の許可マークアップ（`b` `i` `u` `a` の限定）以外を除去し、タイトルに `[<m>]` を付与し、`desktop-entry`・`image-path`・`sound-file` などのヒントとアクション ID のうちホストの資源を指すものを破棄する。サイズ上限とマシンごとのレート制限（既定 20 件 / 分、超過は集約）を設ける。
10. **URL・ファイル起動の保護:** `policy.toml` の `[open].rate_limit` を超える要求は破棄し、1 件の通知で集約して知らせる。`OpenFile` は、同一パス bind 領域内の実在する通常ファイルに限り、実行形式・スクリプト・`.desktop`・AppImage・Java アーカイブなど、開くと実行につながる MIME タイプとファイルモード（実行ビット）を拒否する。`mailto:` は `to` `cc` `bcc` `subject` `body` のみを受理し、`attach` `attachment` などその他のクエリは除去する。
11. **ポリシーファイルの検証:** `policy.toml` / `policy.d` の所有者・書き込み権を検査し、不適切な場合はポリシー全体を無効として起動を拒否する（緩い設定で動作しない）。
12. **`.subspace` の信頼:** `.subspace` はホストの信頼リスト（`trusted.toml`）に登録されたディレクトリでのみ有効（§7.2）。リポジトリが任意のマシンへ誘導することを防ぐ。
13. **ランタイム・ストアの書き込み:** root の daemon がユーザー所有のディレクトリ（`ctl/` `host/`）へ行う操作は、(a) `openat2(RESOLVE_NO_SYMLINKS | RESOLVE_NO_MAGICLINKS)` で開いた dirfd 経由の、(b) `O_CREAT | O_EXCL | O_NOFOLLOW` による空ファイル（マウントポイント）の作成、のみとする。マウントは作成したファイルの fd に対して行い、パス名では行わない。`state`・`boot.json`・`hosts`・`netns` は root 所有ディレクトリに置き、ユーザー所有ディレクトリ内の既存エントリを開いて書くことはしない。`/run/subspace/<uid>/` も root 所有 0700 + 所有者 uid への ACL（--x）とする。
14. **ゲスト供給物の検証:** ゲストが作るソケット・渡す fd・端末出力・`.desktop`・アイコン・通知は非信頼（§3.3）。受け取る fd は型を検証する（PTY master は pty のみ。他は拒否。§8.2）。bridge がゲストの rootfs から読むアイコンは、`RESOLVE_IN_ROOT` で解決できる通常ファイルかつ上限内のサイズ・寸法の PNG / SVG に限る。

### 6.5 認可マトリクス

操作ごとに必要な認可を次に示す。**「所有者照合」は Polkit を使わず、呼び出し元 UID が `machine.toml` の `owner` と一致することの確認のみ**を指す。Action ID は `<id>.` 接頭辞付きで §6.2 に定義する。

| 操作 | `integrated` | `isolated` |
| --- | --- | --- |
| `setup` | `store.setup` | 同左 |
| provision（初回・新しい key） | `image.provision`（発行元を確認できない場合は `image.provision-unsigned`） | 同左 |
| `new` / `clone` | `machine.create-integrated` | `machine.create-isolated` |
| `start` `stop` `restart` `rm` `rename` `snapshot *` `export` `ls` `info` `ps` `kill` `logs` `use` | 所有者照合 | 同左 |
| `run`（ゲストの一般ユーザー） | 所有者照合 | 同左 |
| `run -u root` / `run -u <他ユーザー>` | `machine.root-exec-integrated` | `machine.root-exec-isolated` |
| `recipe apply` | `recipe.apply-integrated` | `recipe.apply-isolated` |
| `device add gpu` / `fuse` / `kvm` | 所有者照合 | `gpu`（world-accessible な render node）と `fuse` のみ可。他は失敗 |
| `device add input` / `uinput` / `usb` | `device.input` / `device.uinput` / `device.usb` | 不可（失敗） |
| `network host` | `network.host` | 同左 |
| `host_access` へ個別ポートを追加 / `["all"]` | `network.host-access` / `network.host-access-all` | 同左 |
| `expose` へポートを追加 | `network.expose` | 同左 |
| `audio = "full"` | `audio.record` | 同左 |
| `wayland = "direct"` | `wayland.direct` | 同左 |
| `ssh_agent = true` | `ssh-agent.use` | 同左 |
| `git_credential` へホストを追加 | `git-credential.grant` | 同左 |
| `bind`（ポリシー内） | 所有者照合 | 同左 |
| `bind`（ドット付きパス・`allow_hidden` 外） | `bind.hidden-path` | 同左 |
| `import` | 取り込む権限ごとに該当 Action + `machine.create-*` | 同左 |
| 権限の取り消し（`device rm` `unbind` `ssh_agent = false` など） | 不要 | 不要 |



---

# Subspace 仕様書 — CLI

> **節:** §7　**決めること:** CLI 構文・用語・解釈規則・破壊的操作・出力・終了コード　**関連クレート:** subspace-cli　**マイルストーン:** M1〜M3  
> 記法・用語・正本の対応: `00-index.md`

## 7. CLI

```text
subspace <command> ...
subspace [<run-opts>] [<user>@]<machine> [--] [<cmd>...]     # run の省略形。正式形は `subspace run`

初期化・診断
  setup [--store native|loopback[:<size>[:prealloc]]] [--yes] [--check | --uninstall]
  doctor [--machine <m>] [--json] [--fix [--yes] [--dry-run]]
  info <m> [--json]

ライフサイクル
  new <name> <image> [--profile integrated|isolated] [--with <recipe>]...
      [--device <class>]... [--bind <src>]... [--bind-ro <src>]... [--net pasta|host]
      [--home <retained-id>] [--set <key>=<val>]... [--allow-unsigned] [--start] [--dry-run] [-y]
  start | stop | restart  <m>... | --all
  rm [-f] [--keep-home] [--dry-run] [-y] <m>...
  rename <old> <new>                       # 停止中のみ
  clone <src> <dst> [--from <snap>] [--profile integrated|isolated]
  use <m>                                  # カレントディレクトリに .subspace を作成し信頼登録

スナップショット
  snapshot create <m> [<snap>] [--label <text>]
  snapshot ls <m>
  snapshot rm [--dry-run] [-y] <m> <snap>...
  snapshot restore <m> <snap> [--only rootfs|home] [--no-safety-snapshot] [--dry-run] [-y]

アーカイブ
  export <m> <file> [--live] [--no-home] [--encrypt]
  import <name> <file> [--new-identity] [--remap-owner]

実行
  run [-u <user>] [-w <dir>] [-e K[=V]]... [-t|-T] [-d] [--ephemeral[=rootfs|all]] [--no-start]
      [--status-fd <n>] <m> [--] [<cmd>...]
  launch <m> <app-id> [<file|uri>...]
  ps [<m>] [--ports]
  kill [-s <sig>] [--tree] [--force] [--force-after <dur>] <m> <session-id>
  logs [-f] [-n <N>] [--audit] <m>
  ports [<m>]

共有・統合
  bind <m> [<src>] [--as <dst>] [--ro] [--once]       unbind <m> <dst>
  device add|rm|ls <m> [<class>]
  link <m> <cmd> [--as <name>] [--force] | --handle <scheme> --app <id>      unlink <m> <target>
  path <m> [--guest] <path>                # ホスト⇔ゲストのパス変換

管理
  ls [-a] [--all-users] [--json] [--names]
  image ls | pull <ref> [--download-only] [--refresh] | provision <alias> | load <name> <rootfs> | rm | prune
  retained ls | rm <id>                    # rm --keep-home で保持した HOME
  recipe ls | apply <m> <name>
  config [get|set|unset] <key> [<value>] [-m <m>] [--all] [--dry-run]
  completions <shell>
  help [<topic>]
```

共通オプション: `--json`（機械可読出力）、`--progress auto|plain|json|quiet`、`-q` / `-v`、`--color auto|always|never`、`--dry-run`、`-y` / `--yes`。

### 7.1 コマンドの意味と用語

操作の意味を次のとおり定義し、ヘルプ・man・README・実装で同じ語を使う。

| コマンド | 意味 | 対象 |
| --- | --- | --- |
| `new` | イメージから**新規作成**する | マシン |
| `clone` | 既存マシン（またはそのスナップショット）の**複製**。新しい識別情報（machine-id・SSH ホスト鍵）を持つ | マシン |
| `import` | `export` の出力（アーカイブ）を**取り込んで**マシンにする | マシン |
| `export` | マシンを**アーカイブに書き出す**（別媒体・別ホストへのバックアップ、移行） | マシン |
| `snapshot restore` | **同一マシンを保存時点へ戻す**（識別情報は維持） | マシン |
| `image pull` | 上流イメージの取得・検証に加え、provision 済みベースの作成まで行う（`--download-only` で取得のみ） | イメージ |
| `image provision` | 取得済みの上流キャッシュから、ベースを（再）作成する | イメージ |
| `image load` | ローカルの rootfs（tar.zst / ディレクトリ）を上流キャッシュとして**登録**する | イメージ |
| `rename` | マシン名の変更 | マシン |
| `use` | カレントディレクトリの既定マシンを設定する | — |
| `link` | ホスト側の入口を作る。`link <m> <cmd> [--as <name>]` は `~/.local/bin/<name>`（`--as` 省略時は `<cmd>`）に shim を生成する。shim は `subspace run <m> -- <cmd> "$@"` と等価で、cwd の扱いは §7.3 に従う。同名の既存ファイルがあれば失敗する（上書きは `--force`）。`link <m> --handle <scheme> --app <id>` は URI スキームの受け口を作る（§10.3）。記録は `machine.toml` の `[[link]]` | マシン |
| `unlink` | `link` が作った入口（shim 名または URI スキーム）を削除する | マシン |

マシンのアーカイブ（`export` / `import`）とイメージ（`image load`）は、コマンド名で区別する。`new` の `<image>` にローカルパスを渡した場合は、`image load` と provision を続けて行う。

### 7.2 解釈規則

- **正式形:** `subspace run <m> -- <cmd>`。マシン名やコマンドの曖昧さがない唯一の構文であり、スクリプト・ドキュメントではこれを使う。
- **省略形:** 第 1 引数が予約語でなければマシン名として扱う。マシン名以降はそのままゲストへ渡す。**予約語**はすべてのサブコマンド名と、将来の追加用の確保語（`build` `up` `down` `exec` `shell` `attach` `inspect` `top` `stats` `cp` `update` `upgrade` `version` `list` `create` `delete` `remove` `status` `push` `pull` `tag` `login` `logout`）。予約語はマシン名にできない。新しいサブコマンドは確保語から選び、既存のマシン名と衝突しない。
- `--all` は `start` / `stop` / `restart` 専用のオプション。複数マシンは並列実行し、1 件でも失敗すれば終了コード 1。
- **マシン解決順:** 明示引数（`--machine` 含む）> `SUBSPACE_MACHINE` > `.subspace`（マシン名 1 行）> `default_machine`。明示引数以外で解決した場合、対話端末では `machine: dev (.subspace)` のように由来を stderr に 1 行表示する（`-q` で抑止）。
- **`.subspace` の信頼:** `.subspace` は、自分が所有し group / other に書き込み権がなく、かつ `trusted.toml` に当該ディレクトリが登録済みのものに限り有効。未登録の場合は無視し、`subspace use <m>` での登録を案内する（リポジトリが任意のマシンへ誘導することを防ぐ）。
- `new <name> <image>` の `<image>` は `ubuntu:24.04` 形式のエイリアス、完全な OCI 参照、ローカルの tar.zst / ディレクトリのいずれか。
- `doctor` は読み取り専用。`--fix` は実行前に変更内容を一覧表示して確認し（`--yes` で省略）、再生成・残骸 GC・GID 再同期のみを行う。ユーザーデータの削除や権限の拡大は行わない。
- `config set` で権限が増える場合は §6.2 の認可を行い、増えた権限を実行前に表示する。
- `ls` は完成したマシン（稼働中・停止中）を表示する。`-a` は中断された処理（`.partial` / `.deleting`）も含める。`--names` は補完用の名前のみの出力。
- `--dry-run` は、変更を行わず、予定される操作（対象・削除範囲・必要な認可）を表示する。対応するコマンドは `new` / `rm` / `snapshot rm` / `snapshot restore` / `image rm` / `image prune` / `retained rm` / `config set` / `doctor --fix`。

### 7.3 同一パス bind と cwd

1. cwd が bind 済み領域内なら、ゲスト内の同一ディレクトリで実行する。
2. 未公開かつ対話 TTY なら「`<cwd>` を `<m>` に公開しますか？ `[once / always / no]`」を確認する（`deny` / `deny_exact` / 常時拒否に該当する場合は提案しない）。
3. 非対話なら公開せずゲスト HOME で実行し、stderr に 1 行警告する。`-w` 明示時は終了コード `125` で失敗する。

| 選択 | 適用 | 永続性 | 削除 |
| --- | --- | --- | --- |
| `once`（`bind --once`） | 稼働中の動的 bind（再起動が不要） | マシンの現在の稼働中のみ。`machine.toml` に記録しない。`stop` で消える | `unbind` または `stop` |
| `always`（`bind` の既定） | 稼働中の動的 bind。以後の起動でも自動適用 | `machine.toml` の `[[bind]]` に記録 | `unbind` |

bind はホスト側のファイルをゲストへ公開する。rw の場合、ゲストはそのディレクトリ内のファイルを読み書き・削除できる。公開前の確認には、パス・読み書き（`ro` / `rw`）・適用範囲（`once` / `always`）を表示し、rw の場合は §3.5 の「bind 領域経由のホスト側実行」の注意を初回のみ表示する。bind は `nosuid,nodev` で適用するため、ゲストが bind 領域内に作る setuid ファイルやデバイスノードはホストでは機能しない。`new` の `--bind <src>` と `--bind-ro <src>` は同一パス公開専用で、パス中の `:` の解釈を要しない。dst を変える必要がある場合は `bind <m> <src> --as <dst>` を使う。

ポリシーで拒否された場合は、拒否理由・該当する規則・解決方法（例: 「`~/.cargo` はドット付きパスです。`sudo` で `policy.toml` の `allow_hidden` に追加するか、管理者認可で一回だけ許可できます」）を表示する。

### 7.4 破壊的操作

| 操作 | 実行前に表示する内容 | 既定の削除範囲 |
| --- | --- | --- |
| `rm <m>` | マシン名、状態、rootfs と HOME のサイズ、スナップショットの件数、`bind` 先（削除されない旨） | **マシンの全データ（rootfs・HOME・スナップショット）を削除。** bind したホスト側のデータは削除しない |
| `rm --keep-home` | 同上、および HOME の退避先 | rootfs・スナップショットを削除し、HOME を `retained/<id>/` へ移して保持。`retained ls` で確認し、`new --home <retained-id>` で再利用、`retained rm` で削除 |
| `snapshot restore` | 対象（rootfs / home / 両方）、戻る内容、**維持される内容**、失われる変更の概要 | 復元前に現在の状態の安全用 snapshot（`pre-restore-<時刻>`）を自動作成する（`--no-safety-snapshot` で省略） |
| `snapshot rm` | スナップショットの識別情報（名前・作成日時・対象・ラベル） | 指定したスナップショットのみ |
| `image rm` / `image prune` | 対象イメージ（種別・名前・digest・サイズ）、参照中のマシンの有無 | 参照されているベースは削除不可 |

- 対話端末では確認プロンプトを表示し、非対話環境では `-y` / `--yes` を要求する（なければ終了コード 3 で失敗）。稼働中のマシンの `rm` には `-f` を要する。
- `rm` は、HOME またはスナップショットを持つマシンでは、マシン名の入力による確認を求める。
- 破棄は `.deleting` への rename でトランザクションとして行い、中断しても `doctor` が回収する。

### 7.5 出力・進捗・中断

- **標準出力は結果データ、標準エラー出力は進捗と診断。** `--json` 指定時は、結果を `{"schema":1, …}` の単一 JSON として標準出力へ出力する。`--progress json` は進捗イベントを NDJSON で標準エラー出力へ出す。
- `new` / `image pull` / `import` / `export` は、次の段階を順に表示する（進捗は標準エラー出力）。

```text
$ subspace new dev ubuntu:24.04
[1/6] イメージ取得        ubuntu:24.04 (28 MiB)           完了
[2/6] 検証                署名・pin・digest         完了 / 発行元不明: 同意が必要
[3/6] provision           パッケージ導入 (3m12s 経過)     実行中
[4/6] ベース確定                                          待機
[5/6] rootfs 作成         snapshot + home                 待機
[6/6] 初期化              ユーザー・machine-id・ロケール  待機
```

- **失敗時の表示:** 失敗した段階、原因、既に完了して残る成果物、再試行コマンド、再試行で再利用されるもの、を表示する。
- **中断（`Ctrl+C`）:** CLI は daemon のジョブへ取消を送り、daemon は直前の段階境界まで巻き戻す。CLI の終了コードは 130。長時間処理は daemon のジョブであり、CLI の切断・端末の閉鎖は取消として扱う。
- **再利用と破棄（§9.7）:** 検証済みの blob と上流キャッシュ・完成済みのベースは残し、`.partial` の途中成果物は破棄する。残骸は `ls -a` と `doctor` に「中断された処理」として表示し、起動・実行の対象にならない。同名の `new` を再実行すると自動的に回収される。

### 7.6 終了コードとエラー

`run`（および省略形）はゲストコマンドの終了コードをそのまま返す。ゲストが取り得る値と Subspace 自身の失敗を区別するため、次の規則を定める。

| 区分 | 規則 |
| --- | --- |
| ゲストの終了 | 終了コードをそのまま返す。シグナルで終了した場合は `128 + シグナル番号` |
| `run` での Subspace 自身の失敗 | 常に `125`。stderr に `subspace: ` で始まる診断（以下の形式）を出す。ゲストが `125` を返した場合と区別するには `--status-fd <n>` を使う |
| `--status-fd <n>` | 終了時に fd `<n>` へ `{"source":"guest"\|"subspace","code":N,"signal":null\|"TERM","error":null\|{…}}` を 1 行出力する。結果の起源を一意に判別できる |
| `126` / `127` | ゲストコマンドが実行不能 / 未発見（ゲスト側の結果として返す） |
| `2` | 引数誤り |

`run` 以外のコマンドは次の終了コードを使う。

| コード | 意味 |
| --- | --- |
| 0 | 成功 |
| 1 | 一部失敗（`--all`） |
| 2 | 引数誤り |
| 3 | 認可の拒否・取消・確認が必要（非対話で `-y` なし） |
| 4 | 対象が存在しない、または状態が不正（稼働中、途中状態など） |
| 5 | 環境要件の不足（`doctor` で解決手順を確認） |
| 6 | ストレージの容量不足 |
| 125 | その他の Subspace 内部の失敗 |
| 130 | 中断（`Ctrl+C`） |

**エラー表示の形式（stderr）:**

```text
subspace: error[E_STORE_FULL]: ベースイメージを展開できません
  対象:     ubuntu:24.04 (upstream)
  原因:     ストアの空きが閾値（max(2 GiB, 5%)）を下回っています（空き 1.1 GiB）
  対処:     `subspace image prune` で不要なイメージを削除するか、ストアを拡張してください
  再試行:   可（`subspace image pull ubuntu:24.04` は取得済みの blob を再利用します）
```

`--json` 指定時は、同じ内容を `{"ok":false,"error":{"code","message","target","cause","remedy","retryable"}}` として標準出力へ返す。エラーコード（`E_*`）の一覧は §16.7 に定義し、man とドキュメントはそこから生成する。

### 7.7 ヘルプ・ドキュメント・補完

- `--help` は、短い説明、よく使う例（3〜5 件）、代表的なオプションを表示する。`subspace help <topic>` は `quickstart` `security` `profiles` `bind` `snapshots` `exit-codes` などの主題別の説明を表示する。
- `man subspace(1)` と、`subspace-new(1)`・`subspace-bind(1)`・`subspace-snapshot(1)` など重要なサブコマンドごとの man ページを提供する。
- `docs/` に「初回作成（quickstart）」「日常利用」「データの復元（restore）」「権限とセキュリティ」を置き、README から導線を設ける。
- bash / zsh / fish の補完を提供する。マシン名・スナップショット名・イメージ名は `ls --names` などの軽量な内部コマンドで動的に補完する（daemon を起こさない）。
- 未知のコマンドは近い候補を提示し、引数不足・設定エラーは関連するヘルプへ誘導する。
- コマンド名・用語・終了コード・出力形式はドキュメントと実装で一致させる（CI で `--help`・man・補完の整合を検査する）。


---

# Subspace 仕様書 — 実行基盤

> **節:** §8　**決めること:** 状態遷移・実行プロトコル・実行セッション・自動停止・起動構成　**関連クレート:** subspace-daemon / subspace-agent　**マイルストーン:** M1  
> 記法・用語・正本の対応: `00-index.md`

## 8. 実行基盤

### 8.1 状態機械

`Stopped → Preparing → Starting → Running → Stopping → Stopped`。いずれの段階の失敗も `Failed` を経て回収し、`Stopped` に戻る。

| 現在 | イベント | ガード | アクション | 次 | 失敗・超過時 |
| --- | --- | --- | --- | --- | --- |
| `Stopped` | `start` 要求 | 所有者照合、`.lock` 取得、ストア空き（§9.3）、`machine.toml` 検証 | 前回の残骸を回収 | `Preparing` | 回収のみ行い `Stopped` のまま |
| `Preparing` | 準備完了 | 10 秒以内 | `/run/subspace/<uid>/<m>/` 作成（§4）、`boot.json`・`hosts` 生成、実効リソース算出 | `Starting` | `/run` の生成物を削除して `Failed` |
| `Starting` | `agent.sock` の出現 | 15 秒以内 | `subspace-net@` → `subspace@` を起動、bridge 起動要求（Cold Path のみ） | `Running` | unit 停止、netns・マウントを回収して `Failed` |
| `Running` | `stop` 要求・`auto_stop`・ホスト停止 | `.lock` 取得 | agent へ停止要求 → unit 停止 | `Stopping` | — |
| `Running` | unit の異常終了 | — | 回収を開始 | `Failed` | — |
| `Stopping` | unit 停止完了 | 30 秒以内 | ストア・ネットワーク・`/run` の回収 | `Stopped` | 超過で `cgroup.kill` |
| `Failed` | 回収完了 | — | エラーを記録 | `Stopped` | `doctor` が残骸を報告 |
| 任意 | daemon の再起動 | — | `/run/subspace/` と systemd / machined から状態を再構築 | 変化なし | ゲストは稼働を続ける |

- 状態は daemon のみが `/run/subspace/<uid>/<m>/state` へ書く。マシンごとの排他は `machines/u<uid>/<m>/.lock`（`flock`）。`rm` と `start` の並行実行は排他で直列化する。pull / provision はストア単位で直列化し、1 ユーザーあたりの同時ジョブ数に上限を設ける。
- 各段階に逆操作（ロールバック）を持ち、`start` は冪等で再入可能。起動時の最初に前回の残骸（残存マウント・unit・`.partial`・`.deleting`）を回収する。
- **daemon の再起動・更新はゲストの稼働に影響しない。** daemon は起動時に `/run/subspace/` と systemd / machined の状態から現在の状態を再構築する。
- タイムアウト: Preparing 10 秒、Starting（agent 出現待ち）15 秒、Stopping 30 秒（超過で `cgroup.kill`）。

| 段階 | 処理 |
| --- | --- |
| Warm Path | `ctl/agent.sock` へ同期接続。成功すれば §8.2 へ |
| Preparing | daemon が所有者を検証し、`/run/subspace/<uid>/<m>/` と `boot.json`（環境変数・ホスト GID・ロケール・マップ範囲）を作成。`hosts` を生成。実効リソース値を算出 |
| Starting | CLI が `subspace-bridge@<m>.service`（user）を起動（Cold Path のみ）。bridge は nspawn と**並行**に起動してよい（ソケットはディレクトリ bind のため後から出現して構わない）。daemon が `subspace-net@<uid>-<m>.service`（netns + pasta）を `BindsTo` 付きで起動し、続けて `subspace@<uid>-<m>.service` を起動 |
| Running | `inotify` で `agent.sock` の出現を確認 |
| Stopping | agent へ停止要求 → unit 停止 → ストア・ネットワークの回収 |

bridge の寿命は graphical session に従属する。bridge が不在でも CLI 用途は動作し、bridge の復帰後にゲストアプリが再接続する。

### 8.2 実行プロトコル

`SCM_RIGHTS` による fd 受け渡しで、入出力を agent に中継させない（ホストの TTY の fd は渡さない。下記）。接続時に版を交渉し、不一致なら再起動を促す（ホスト更新後に稼働中の旧 agent が残る場合の検出。`ls` と `ps` に `stale` と表示）。

| モード | 動作 |
| --- | --- |
| TTY | agent が PTY を確保し master fd を CLI へ渡す。CLI は端末を raw 化して master と直接 I/O し、`SIGWINCH` で `TIOCSWINSZ` を直接発行する |
| 非 TTY | CLI の stdin / stdout / stderr のうち TTY でないもの（ファイル・pipe・ソケット）を agent へ渡し、agent が fd 0/1/2 へ `dup2` して `execve` する。TTY の fd は渡さず、CLI が pipe を作って中継する |

**ゲストが供給するものの扱い（非信頼）:**

`agent.sock` はゲストが作る。`integrated` ではゲストの同一 UID のプロセスが偽装でき、Warm Path は daemon を経由しないため、CLI は agent を信頼しない前提で次を守る。

- ホストの端末（TTY）の fd を agent へ渡さない。`-T`（PTY なし）で fd 0/1/2 が TTY の場合は、CLI が pipe を作って中継する（ホストの端末への `ioctl`（`TIOCSTI` など）をゲストに許さない）。
- agent から受け取る fd は、個数と型を検証する。PTY master は pty の master 側（`TIOCGPTN` が成功する）に限り、それ以外は拒否して `E_PROTO_BAD_FD` とする。受信は `MSG_CMSG_CLOEXEC` で行う。
- 端末へ中継する出力のうち、端末の応答（入力側への書き戻し）を誘発する系統のシーケンス（DECRQSS、OSC 52 の読み出し、タイトル・属性の報告要求など）は既定で遮断する。`--raw-tty` で無効にできる。遮断した件数は `-v` で表示する。
- `SO_PEERCRED` の uid が、ゲストの一般ユーザー（`integrated`: 所有者 uid、`isolated`: マップ後の範囲内の所有者）であることを確認する。これは他ユーザーの `agent.sock` への誤接続を防ぐための検査であり、偽装の防止ではない。

**root・他ユーザーでの実行（`run -u`）〔M0〕:**

agent は一般ユーザーで動くため、`-u root` と `-u <他ユーザー>` は agent では実行できない。経路は次のとおり。

1. CLI が daemon へ要求を送る。daemon は §6.5 の Action で認可する（差分は「マシン・実行ユーザー」。コマンド引数は含めない）。
2. daemon が machined の `OpenMachineShell`（PTY）でゲスト内に該当ユーザーのセッションを開き、PTY master を `SCM_RIGHTS` で CLI へ渡す。CLI は TTY モードと同様に中継する。
3. 非 TTY の入出力は CLI が pipe で中継する。終了コードは daemon が取得して CLI へ返す。
4. この経路は agent の cgroup 配下ではない。daemon が実行セッション ID（`r-` 接頭辞）を割り当て、`ps` に `root` の印を付け、`kill` は daemon 経由で転送する。
5. 〔M0〕で `OpenMachineShell` の cgroup 配置・終了コード・環境変数・`isolated` での挙動を検証する。不足があれば、ゲスト内 root 専用の socket-activated サービス（ソケットは root 所有ディレクトリに置き、daemon のみが接続する）へ変更する。

### 8.3 プロセス管理（実行セッション）

- 実行 1 回が 1 **実行セッション**（以下、本章の「セッション」は実行セッションを指す。ホストのログインは「GUI セッション」と書く）であり、`<session-id>`（`r-` + 6 桁の 16 進）で識別する。agent は `Delegate=yes` の cgroup 配下に実行セッションごとの `run-<id>/` を作成し、`clone3(CLONE_INTO_CGROUP)` で起動する。
- `ps` は実行セッション単位で ID・ゲスト内 PID・コマンド・開始時刻・状態・`-d` の有無を表示する。`kill` が受け付ける ID は実行セッション ID のみ（PID ではない）。
- **`kill`:**

| 指定 | 動作 |
| --- | --- |
| `kill <m> <id>` | 実行セッションの主プロセスへ `SIGTERM` を `pidfd_send_signal` で送る |
| `-s <sig>` | 指定シグナルを主プロセスへ送る |
| `--tree` | 実行セッションの cgroup 内の全プロセスへ指定シグナルを送る（列挙と送信の間の競合があり得るため、ベストエフォート） |
| `--force-after <dur>` | 送信後、`<dur>` を過ぎても実行セッションが残る場合に `cgroup.kill` を行う |
| `--force` | `cgroup.kill`（`SIGKILL`。cgroup 内の全プロセスへ原子的に送る）。任意のシグナルではなく強制終了専用 |

- 非 detached の実行セッションは、CLI の切断時に `SIGHUP`、猶予後に `cgroup.kill` で実行セッション単位に回収する。`-d`（detached）の実行セッションは CLI の終了後も存続し、`ps` で確認・`kill` で終了できる。実行セッションは cgroup に属するプロセスが 1 つでも残る限り存続する（`tmux` などが fork して残す場合も含む）。
- agent の exec コアは同期・最小依存とし、D-Bus を伴う機能は `dbus` モード（別プロセス）に分ける。常駐 RSS の目標値は 〔M0〕の実測で確定する。

### 8.4 環境変数

環境変数はゲストの `systemd --user` 環境を基礎とし、ホストからは `TERM` `COLORTERM` `LANG` `LC_*` と `[env].pass` のみ引き継ぐ。

```text
WAYLAND_DISPLAY=/run/subspace/host/wayland-0     DISPLAY=:1000
PIPEWIRE_REMOTE=/run/subspace/host/pipewire-0    # PULSE_SERVER はゲスト内 pipewire-pulse が提供
SSH_AUTH_SOCK=/run/subspace/host/ssh-agent.sock  # ssh_agent = true のとき
BROWSER=/run/subspace/guest/bin/xdg-open         ELECTRON_OZONE_PLATFORM_HINT=auto
PATH の先頭に /run/subspace/guest/bin
GIT_CONFIG_COUNT/KEY_0/VALUE_0 で credential.helper を注入（~/.gitconfig は書き換えない）
```

### 8.5 自動停止

`auto_stop = "idle:<期間>"` のとき、マシンは**次のいずれも存在しない状態**が期間続くと停止する（`idle` は「ゲスト内に実行中プロセスがない」と同義ではない）。

| アクティブと見なすもの | 備考 |
| --- | --- |
| agent の実行セッション | cgroup にプロセスが残る間。`run -d` と、実行セッションから起動して残った `tmux` などを含む |
| GUI クライアント | Wayland（security context 経由）と Xwayland の接続 |
| 転送接続 | pasta で確立中の TCP 接続 |
| `subspace-keepalive.slice` 内のプロセス | 長時間稼働させたいサービス向けの明示的な除外手段 |

次のものは**アクティブと見なさない**ため、動作中でも停止され得る: ゲスト内の systemd サービス（Web サーバー・DB を含む）、タイマー、接続のないバックグラウンドプロセス。

- ゲスト内で停止させたくないサービスは、ユニットに `Slice=subspace-keepalive.slice` を指定するか `subspace-keepalive <cmd>` で起動する。常時稼働のマシンは `auto_stop = "never"`（既定）を使う。
- `config set auto_stop` と、`idle` が設定されたマシンの `start` 時に、「バックグラウンドサービスが動作中でも停止します」と表示する。
- 停止はグレースフル（§8.1 Stopping）。停止の 60 秒前に、bridge 稼働時はデスクトップ通知で知らせ、その間に新しい `run` があれば取り消す。

### 8.6 ホストイベントとの関係

| イベント | 動作 |
| --- | --- |
| ホストのシャットダウン | `subspace@.service` はストア・ネットワークより先に停止する。`TimeoutStopSec=30s`、超過は `cgroup.kill` |
| ホストのサスペンド・復帰 | マシンは凍結されたまま継続する。復帰後に bridge が各接続を再確立し、ホスト時刻はゲストと共有 |
| グラフィカルセッションの終了 | bridge が停止し、ゲストの GUI アプリは接続断で終了する。マシンは稼働を続ける（`auto_stop` に従う）。次回ログインで bridge が起動し、`autostart = "login"` のマシンを起動する |
| コンポジタの再起動 | bridge が security context を再登録する。ゲストの GUI アプリは接続断で終了する（再接続はしない） |
| `subspace` パッケージの更新 | 稼働中のゲストは旧 agent のまま動作し、版交渉で検出して `stale` と表示する。再起動で新しい agent になる |
| ホストの OOM | `OOMScoreAdjust=300` により、ゲストのプロセスが優先的な対象になる |
| 他ユーザーの利用 | マシンはユーザー単位の名前空間で分離される（§4） |

### 8.7 起動構成（transient unit と nspawn 引数）

`start` が daemon に作らせる unit と `systemd-nspawn` の引数の正本を示す。`<…>` は起動時に算出する値で、`.nspawn` と drop-in は生成しない（§2 D06）。

```text
unit: subspace@<uid>-<m>.service（transient。型付きプロパティで作成）
  Type=notify                Delegate=yes             KillMode=mixed
  Slice=machine.slice        OOMScoreAdjust=300       TimeoutStopSec=30s
  RequiresMountsFor=/var/lib/subspace
  BindsTo=subspace-net@<uid>-<m>.service   After=subspace-net@<uid>-<m>.service
  MemoryMax= MemoryHigh= MemorySwapMax= TasksMax= CPUWeight= CPUQuota=   # §5.2 の実効値
  LimitNOFILE=1048576                     # gpu クラスが有効なときのみ
  DevicePolicy=closed
  DeviceAllow=char-pts rw
  DeviceAllow=<デバイスクラスごとのノード>   # §11.1。〔M0〕: nspawn が通常必要とする最小集合を確定

ExecStart=systemd-nspawn
  --keep-unit --boot --settings=no --quiet
  --machine=subspace-<uid>-<m>
  --directory=/var/lib/subspace/machines/u<uid>/<m>/rootfs
  --hostname=<m>
  --private-users=identity                                  # integrated
  --private-users=pick --private-users-ownership=map        # isolated
  --network-namespace-path=/run/subspace/<uid>/<m>/netns
  --resolv-conf=off --timezone=bind --link-journal=no
  --tmpfs=/dev/shm:size=<実効 shm_size>                      # 〔M0〕: /dev/shm への --tmpfs が使えるか
  --bind-ro=/usr/lib/subspace/guest:/run/subspace/guest
  --bind-ro=/run/subspace/<uid>/<m>/boot:/run/subspace/boot
  --bind=/run/subspace/<uid>/<m>/ctl:/run/subspace/ctl
  --bind-ro=/run/subspace/<uid>/<m>/host:/run/subspace/host
  --bind-ro=/run/subspace/<uid>/<m>/hosts:/etc/hosts
  --bind=/var/lib/subspace/machines/u<uid>/<m>/home:/home/<user>[:idmap]   # idmap は isolated のみ（〔M0〕: オプション名と挙動）
  # デバイスと利用者の bind（§7.3、§11.1）は daemon が追加する。bind はすべて nosuid,nodev
```

- **原則 9（起動時にゲストの rootfs へ書かない）との対応:**

| nspawn の既定動作 | 本仕様の扱い |
| --- | --- |
| `/etc/resolv.conf` の更新 | `--resolv-conf=off`。作成時に、pasta の DNS 転送アドレス（固定値。〔M0〕）を指す静的ファイルを書く（§9.2） |
| `/etc/localtime` の更新 | `--timezone=bind`（ホストのファイルを bind。作成時に空のマウントポイントを用意する） |
| `/etc/machine-id` の初期化 | 作成時に確定させる（§9.2）。起動時に nspawn が書く経路を残さない |
| journal のホスト側リンク | `--link-journal=no` |
| bind 用マウントポイントの作成 | 作成時と `bind` 時に daemon が空ディレクトリ・空ファイルとして作る（原則 9 の (c)） |

- 〔M0〕: 起動前後の `rootfs` の btrfs generation を比較し、起動で書き込みが起きないことを検証する。
- `--ephemeral` を使う `run --ephemeral` は、nspawn が `rootfs` と同じ親ディレクトリに一時 subvolume（`.#` で始まる名前）を作る。異常終了で残るため、daemon が起動時と `doctor --fix` で回収する（§9.7）。


---

# Subspace 仕様書 — イメージとストレージ

> **節:** §9　**決めること:** イメージ取得・provision・作成・ストア・スナップショット・アーカイブ　**関連クレート:** subspace-store　**マイルストーン:** M1〜M3  
> 記法・用語・正本の対応: `00-index.md`

## 9. イメージとストレージ

### 9.1 イメージ取得と provision

開発者はイメージを配布しない。`/usr/share/subspace/images.toml` はエイリアス（`ubuntu:24.04` 等）からディストロ公式レジストリ上の参照への対応表で、各エイリアスに、発行元の確認方法として「署名ポリシー（署名者の identity・発行者の固定）」と「`pin`（Subspace のリリース時点で確認した上流 digest。`x86_64` / `aarch64` ごと）」の一方または両方を持つ。どちらも持たないエイリアスは、発行元を確認できないものとして扱う。`policy.toml` の `[images].registries` で取得先を制限する。

処理は次の 2 段階のキャッシュで構成し、各段階の成果物を独立して再利用する。

| 段階 | 成果物 | 内容 |
| --- | --- | --- |
| 1. upstream | `images/.blobs/` と `images/upstream-<name>-<digest12>/`（RO subvolume） | 公式 OCI イメージの取得・検証・展開 |
| 2. base | `images/<name>-<key12>/`（RO subvolume） | provision 済みのローカルベースイメージ |

`image pull <ref>` は段階 1 と 2 の両方（取得から provision 済みベースの作成まで）を行う。`--download-only` は段階 1 で止める。`image provision <alias>` は取得済みの upstream から段階 2 のみを行う。`new` はベースが無ければこれらを順に呼ぶ。

1. **pull（段階 1）:** 公式 OCI イメージを TLS 経由で取得し（`pin` を持つエイリアスは、タグではなく `pin` の digest 参照で取得する）、manifest・各レイヤーの digest を検証して一時 subvolume へ展開する（`cap-std` でターゲット外への symlink・hardlink 脱出を防ぐ。複数レイヤーは順に適用し、whiteout を厳密に処理する。総容量・エントリ数・展開比に上限を設ける）。取得済みの blob は内容アドレスでキャッシュし、再試行時に再取得しない。
2. **署名検証:** `images.toml` が署名ポリシーを持つエイリアスは、cosign 互換の署名（Sigstore バンドル。署名者の identity・発行者・digest を固定）を検証する。信頼ルートはパッケージに同梱し、検証に Subspace 用の外部サービスを要しない。
   - **`verify = "required"`（既定）:** 署名検証に失敗したら**停止する**（警告のみで続行しない。`pin` が一致していても停止する）。署名ポリシーのないエイリアスは `pin` の digest との一致を確認し、一致すれば「発行元確認済み（pin）」として続行する。署名も pin も成立しないイメージ（署名の提供がなく `pin` もない、または取得した digest が `pin` と異なる）は、取得元レジストリ・参照・digest・「digest は取得内容の完全性のみを示し、発行元は確認できない」旨を表示し、利用者が `--allow-unsigned`（または対話での明示同意）で受け入れた場合のみ続行する。同意はその digest に限り有効で、同じタグの digest が変わった場合は旧・新の digest を表示して再度同意を求める。確認結果（`signature` / `pin` / `unsigned-accepted`）と受け入れの事実は `image.json` の `trust` と監査ログに記録する。provision は `image.provision-unsigned` の認可を要する。
   - **`strict`:** 発行元を確認できないイメージを一切拒否する。**`off`:** 管理者が `policy.toml` で明示した場合のみ。署名検証と pin 照合を行わず digest 検証のみになり、`doctor` が警告する。
   - **`pin` の運用:** `pin` は Subspace のリリースごとに更新する。`pin` が古いと新規ベースも古くなるため、`image ls` は `pin` の日付を表示し、`max_age` の警告（下記）が適用される。最新の上流を使いたい場合は `image pull <ref> --refresh` で取得し直す（`pin` とは一致しないため、署名があれば署名で、なければ同意で扱う）。
3. **provision（段階 2）:** `/usr/share/subspace/provision/<distro>.toml`（パッケージ一覧・mask 対象・ユニット設定・ゲスト最低版の宣言）に従い、一時的な非 boot の nspawn 内（pasta 接続）でパッケージマネージャを実行する。導入物: systemd、`dbus-user-session` 相当、PAM systemd、Xwayland、Mesa・Vulkan ICD、`pipewire-pulse`、最小フォント、ロケールソース、`ca-certificates`。ホストと競合する `systemd-networkd` `-resolved` `-timesyncd` `-udevd`、NetworkManager、getty は mask する。ゲストに `sudo` / `su` の経路は設けない（§2）。
4. **seal:** 結果を `images/<name>-<key12>/`（RO subvolume）として保存する。`key = sha256(upstream digest ‖ provision digest ‖ guest ABI)`。同じ key のベースがあれば再利用する（`new` は snapshot のみ）。`image.json` に上流参照・digest・署名状態・ビルド時刻・レシピ digest・導入パッケージの一覧を記録する。

provision はディストロのパッケージスクリプトを root 権限（userns なし）で実行するため管理者認証を要し、ホストへのパッケージ導入と同等の信頼を上流に置く。初回は回線次第で数分かかる。オフライン環境では、取得済みの upstream キャッシュまたは `image load` を使う。

**更新とセキュリティ修正:** Subspace は自動更新を行わない。`subspace` の更新でレシピが変わると新しい key で次回に再 provision され、古いベースは `image prune` まで残る。ベースの更新は新規マシンにのみ影響し、既存マシンはゲストのパッケージマネージャで更新する（`run -u root` の認可を要する。`integrated` では管理者認証。§6.5）。ベースの経過日数が `[images].max_age`（既定 90 日）を超える場合、`new` は警告し、`image pull --refresh` で上流を再取得してベースを再作成する手順を案内する（`image ls` は経過日数を表示する）。

### 9.2 作成（Finalize）

1. `images/<…>` から `machines/u<uid>/<m>.partial/rootfs` へ subvolume snapshot（O(1)）。`home` subvolume を作成（`--home <retained-id>` 指定時は保持済み HOME を移して使う）。
2. ホスト所有者と同一の `uid` / `gid` / `user` / `shell` をパスワードロックで追加し、`/var/lib/systemd/linger/<user>` を作成する。
3. `machine-id` の新規生成、`/etc/locale.conf`、静的な `/etc/resolv.conf`（pasta の DNS 転送アドレスを指す。固定値は〔M0〕）、`/etc/localtime` と bind 用マウントポイント（`/run/subspace/{guest,boot,ctl,host}`・`/etc/hosts`・`/home/<user>`）の用意を行う。ホスト名は nspawn の `--hostname=<m>`、タイムゾーンは `--timezone=bind` で与える（§8.7）。ロケール生成はゲストの generator が初回起動時に `localedef` で実行する。
4. `machine.toml` を書き、`.partial` を最終名へ `rename` して初めてマシンが現れる（コミット点）。
5. `host-<name>` 補助グループ（§11.1）は、起動ごとにゲスト内の `systemd-sysusers` が `boot.json` のホスト GID から**管理対象エントリのみ**を更新する。既存グループは編集しない。

`clone` は同じ手順を再実行し、`machine-id` と SSH ホスト鍵（`/etc/ssh/ssh_host_*`）を初期化する。`restore` は識別情報を維持する。

### 9.3 ストア

- `setup` が `/var/lib/subspace` の FS を検査する。btrfs ならそのまま、それ以外は `--store loopback[:<size>[:prealloc]]` の明示同意でループバック btrfs を作成する（`compress=zstd:1,noatime,discard=async`、systemd mount unit、週次 `fstrim`）。サイズ未指定の場合は、既定値（ホスト FS の空きの 50%、上限 256 GiB）を提示して確認する。イメージファイルが btrfs 上に置かれる場合は `NOCOW`（`chattr +C`）で作成し、二重 CoW を避ける。
- **ENOSPC 対策:** ループバックの論理サイズ・ホスト FS の実空き容量・btrfs 内部の割当・snapshot による保持量は別の制約として扱う。ホスト FS の空きが閾値（既定 max(2 GiB, 5%)）を下回ると、daemon は `start` / `snapshot` / `pull` / `new` を拒否し、実行中のマシンへは通知する。`doctor` が警告する。`disk_max` は btrfs qgroup（simple quota）で制限する。
- **btrfs 上の注意:** `NOCOW` ファイル（DB・VM イメージなど）は snapshot 取得後の最初の書き込みで CoW となり、断片化と使用量の増加を招く。`snapshot create` は rootfs 内に `NOCOW` ファイルが多い場合に警告する。

### 9.4 スナップショット

- `snapshot create` は稼働中でも可能。マシンの cgroup を `cgroup.freeze` で凍結し（上限 3 秒。超過時は解凍して失敗）、`sync` の後に `rootfs` と `home` を連続して snapshot して解凍する。保証は **crash-consistent** であり、アプリケーション整合性は保証しない（`meta.json` に記録）。
- `snapshot ls` は、名前・作成日時・対象（rootfs / home / 両方）・ラベル・排他使用量・整合性（crash-consistent / 停止中）を表示する。
- `snapshot restore` は停止中のみ。対象（`rootfs` / `home` / 両方）、戻る内容、維持される内容（例: `--only rootfs` は HOME を保持したまま OS だけを戻す）を実行前に必ず表示し、現在の状態の安全用 snapshot（`pre-restore-<時刻>`）を自動作成する。
- `run --ephemeral` は nspawn の `--ephemeral`（btrfs snapshot）に委譲し、**rootfs のみ**を破棄対象とする。HOME も破棄するには `--ephemeral=all`（daemon が HOME の一時 snapshot を作成して終了時に削除）。
- **スナップショットはバックアップではない。** スナップショットは同じストア上のデータ保護機能であり、ディスク障害・ストアの破損・誤った `rm` には備えられない（`rm` はスナップショットも削除する）。別媒体・別ホストへの保護には `export` を使う。ヘルプ・man・`snapshot create` の出力に同じ注意を表示する。

### 9.5 エクスポート / インポート

- **`export` は停止中のマシンを基本とする。** 稼働中のマシンに対しては、`--live` を明示した場合のみ許可する。`--live` は一時的な snapshot（§9.4 と同じ凍結手順。rootfs と HOME を同時刻で取得）を作成し、そのスナップショットからアーカイブを生成した後に削除する（途中で失敗しても一時 snapshot と `<file>.partial` を回収する）。出力は `<file>.partial` に書き、完了後に `rename` する。
- 形式は rootfs・home・`manifest.json`（schema、profile、ファイルごとの sha256、元の uid 範囲、記録されていた権限）を含む tar.zst。以下を保存・復元する: 数値 UID/GID（`--numeric-owner`）、パーミッション・setuid / setgid / sticky、symlink・hardlink、ACL、拡張属性（`security.capability` を含む）、sparse ファイル、デバイスノード。`--no-home` は HOME を除外する。
- **アーカイブは HOME 内の SSH 鍵・トークン等を含み得る。** 既定では暗号化せず、`export` は警告を表示する。`--encrypt` はパスフレーズまたは受信者鍵（age 互換）で暗号化する。
- `import` は `cap-std` で展開し、manifest の検証後に finalize する（`clone` 相当の識別情報初期化は行わず、`--new-identity` で明示）。manifest に記録された権限（device・network・audio・ssh_agent など）は**自動的に有効にならず**、§6.2 の Action で権限ごとに認可する。**未信頼のアーカイブを `import` して起動することは、その作成者のコードを実行することと同じ**である旨を表示する。
- **所有者の UID が異なる場合:** `integrated` のアーカイブは数値 UID/GID をそのまま持つため、取り込み先の所有者と異なる場合は既定で失敗する（`E_IMPORT_OWNER_MISMATCH`）。`--remap-owner` を明示した場合のみ、`.partial` 内で数値 ID を一括変換する（失敗時は `.partial` ごと破棄）。`isolated` は bind 時の idmap をマシンの `owner` から都度算出するため、UID の違いで失敗しない。アーカイブ内の `[[grant]]` は取り込まず、権限は §6.2 で改めて認可する。
- 往復テスト（`getfacl` / `getfattr` / `getcap` の差分ゼロ）を CI に含める。

### 9.6 レシピ

冪等なスクリプトとメタデータ（対応ディストロ・必要デバイス・カーネル要件）で構成し、`recipe.apply-*` 認可で実行する。標準提供は `steam`（`i386` / `multilib`、32bit Mesa・Vulkan ICD）のみ。ユーザーレシピは `~/.config/subspace/recipes/` のローカルファイルとし、リモートからの取得機能は持たない。

### 9.7 中断・失敗時の成果物

長時間処理（pull / provision / new / import / export / snapshot）は、完成した成果物だけが通常の名前で現れ、途中の成果物は `.partial` の名前で隔離される。

| 成果物 | 中断・失敗時 | 再試行時 |
| --- | --- | --- |
| OCI blob（digest 検証済み） | 保持 | 再取得しない |
| upstream キャッシュ（RO subvolume） | 完成していれば保持 | provision から再開 |
| provision 中の作業 subvolume | 破棄（途中状態は再開しない） | upstream から再実行 |
| 完成済みのベース | 保持 | `new` が再利用 |
| マシンの `.partial` | 破棄 | 同名の `new` が回収して作り直す |
| `export` の `<file>.partial` と一時 snapshot | 破棄 | 再実行 |
| `.deleting`（`rm` 途中） | 次回の daemon 操作または `doctor --fix` で回収 | — |
| `run --ephemeral` の一時 subvolume（`rootfs` と同じ親にできる `.#…`） | 異常終了で残る。次回の起動時と `doctor --fix` で回収 | — |

`.partial` / `.deleting` は `ls -a` と `doctor` に「中断された処理」として表示し、起動・実行・`export` の対象にならない（マシンとして誤認されない）。回収はユーザーデータ（完成済みのマシン・HOME・スナップショット・retained）を決して対象にしない。


---

# Subspace 仕様書 — デスクトップ・開発ツール統合

> **節:** §10　**決めること:** Wayland・Xwayland・音声・通知・Portal・URL・SSH/Git・機能対応表　**関連クレート:** subspace-bridge / subspace-agent　**マイルストーン:** M4〜M5  
> 記法・用語・正本の対応: `00-index.md`

## 10. デスクトップ・開発ツール統合

### 10.1 Wayland と Xwayland

- **security-context:** bridge が `wp_security_context_v1` を登録し（`sandbox_engine = "<id>"`、`app_id = "<id>.<m>"`、`instance_id` = 起動ごとの UUID）、`host/wayland-0` を待受ける。listen ソケットは bridge が保持するため、コンポジタの再起動後も同一ソケットで再登録できる。登録後はゲストアプリとコンポジタが直接通信し、dmabuf・shm のゼロコピー描画、`text-input-v3`、クリップボード、DnD がそのまま動く。
- **direct:** ホストの `wayland-0` を daemon が `host/wayland-0` へ bind mount する（ホスト mount ns で実行。`host/` の bind 経由で稼働中のゲストへ伝播）。ホスト再起動時は bridge が検知して daemon に再 bind を依頼する。特権プロトコルの制限が失われるため、TTY での明示同意と `wayland.direct` 認可を要する。
- **Xwayland と XWM〔M0〕:** ゲスト内で user socket activation により `Xwayland :1000 -rootless -terminate -listenfd …` を起動し、ゲストの `/dev/shm`・IPC 名前空間を共有して MIT-SHM を成立させる。ホスト側 Xwayland は使わない。通常のコンポジタは自分が起動した Xwayland にしか XWM 接続（と `xwayland_shell_v1`）を渡さないため、ゲスト内の Xwayland には XWM が別途必要になる。`subspace-agent xwm`（Wayland クライアントとして X11 ウィンドウを `xdg_toplevel` / `xdg_popup` に対応づけ、フォーカス・サイズ変更・X11 と Wayland のクリップボード / DnD を橋渡しする。xwayland-satellite と同種の方式。既存実装の採用か自作かは〔M0〕で決定）を Xwayland と同じユニットで起動する。**ゲスト内のすべての X11 アプリは単一の Wayland クライアント（単一の security context）として扱われ、X11 アプリ間の隔離は提供しない**（ホストへの影響は他の Wayland クライアントと同じ制約内）。
- コンポジタ対応（Mutter / KWin / wlroots 系 / Hyprland）は〔M0〕で一覧化し（§1.6）、`doctor` が検査する。

### 10.2 音声・通知・Portal・フォント・IME

| 機能 | 実装 |
| --- | --- |
| 音声 | bridge がホスト PipeWire へ security context を登録し、`host/pipewire-0` で待受ける。再生のみ（録音はホストの Portal 承認が必要）。`audio = "full"` はホストの通常ソケットを daemon が bind する。これは PipeWire 全体への制限なしの接続であり、録音に限らず他アプリの音声・カメラ・画面キャプチャのノードにも接続し得る（`audio.record` 認可。§6.2）。ゲスト内 `pipewire-pulse` が PulseAudio 互換を提供する。PipeWire が無いホストは音声非対応 |
| 通知・Portal | `subspace-agent dbus` がゲストのセッションバス上で下表のインターフェースを提供し、`portal.sock` 経由で bridge へ。通知名に `[<m>]` を付与。D-Bus activation でオンデマンド起動。通知はサニタイズとレート制限を行う（§6.4） |
| フォント | ホストの `/usr/share/fonts` と `~/.local/share/fonts` をゲストへ ro bind |
| IME | Wayland は `text-input-v3`。X11 アプリ向けに `ime = "fcitx5" \| "ibus"` でホストの入力メソッド D-Bus のみを限定中継（M5） |

**D-Bus 実装範囲（これ以外は未実装で、`UnknownMethod` / `NotFound` を返す。完全な xdg-desktop-portal の代替ではなく、「xdg-desktop-portal 互換」とは表記しない）:**

| 名前 | メソッド / シグナル |
| --- | --- |
| `org.freedesktop.Notifications` | `Notify`、`CloseNotification`、`GetCapabilities`、`GetServerInformation`、`NotificationClosed`、`ActionInvoked` |
| `org.freedesktop.portal.Settings` | `Read`、`ReadAll`、`SettingChanged`（`org.freedesktop.appearance` の `color-scheme` / `accent-color` / `contrast`、フォントスケール） |
| `org.freedesktop.portal.OpenURI` | `OpenURI`、`OpenFile`（fd 渡し。許可領域内の実在ファイルのみ。§6.4 の MIME・実行ビット制限） |

### 10.3 URL・ファイル・アプリ公開

- **ゲスト → ホスト:** `xdg-open` shim が URI・パスを bridge へ送る。bridge は許可スキームまたは同一パス bind 領域内の実在ファイルのみ受理し、ホストの Desktop Portal で開く。レート制限（§6.4）を超える要求は破棄する。
- **ホスト → ゲスト:** `link --handle <scheme> --app <id>` が `Exec=subspace launch <m> <id> %u` のホスト側 `.desktop` を生成し、OAuth コールバックや `steam://` `vscode://` をゲストアプリへ渡す。
- **アプリ公開:** bridge がゲスト `rootfs` 内の `/usr/share/applications` と icon theme を inotify で監視し、`~/.local/share/applications/subspace-<m>-<id>.desktop` を自動生成・更新・削除する。`rename` 時は再生成する。

### 10.4 SSH・Git

- `~/.ssh` は bind 禁止。`ssh_agent = true` のとき、bridge が `host/ssh-agent.sock` で待受け、ホストの agent へ**メッセージを種別で絞って**中継する（`REQUEST_IDENTITIES` と `SIGN_REQUEST` のみ許可。鍵の追加・削除・ロック・拡張は拒否）。ゲストはロード済みの全鍵で署名できるため、`ssh-add -c`（署名ごとの確認）を推奨する。
- Git は `git-credential-subspace` が bridge 経由でホストの `git credential fill` に `get` のみ問い合わせる（§6.4 の許可判定）。

### 10.5 `launch` の失敗診断

`launch` は失敗を次のとおり区別して表示する（エラーコードと対処を併記）。

| 原因 | 表示 |
| --- | --- |
| アプリ未インストール | `E_APP_NOT_FOUND`: ゲストに `<app-id>` がない。`run <m> -- <pkg-manager>` の案内 |
| GUI 接続が成立しない | `E_GUI_NO_COMPOSITOR` / `E_GUI_BRIDGE_DOWN`: bridge 停止、security context 非対応、`wayland = "off"` のいずれかを特定し、`doctor --machine <m>` を案内 |
| 権限不足 | `E_PERM_AUDIO_RECORD` など: 必要な設定と `config set` の手順（認可を要する旨） |
| Portal 機能が未実装 | `E_PORTAL_UNSUPPORTED`: 実装範囲（§10.2）外であること |

### 10.6 機能の対応状況

GUI・音声・IME・Portal は、環境ごとに「利用可能」「制限付き」「非対応」を次のとおり区別する。実際の判定結果は `info <m>` と `doctor --machine <m>` に表示する。

| 機能 | security-context 対応コンポジタ | `direct`（明示同意） | `wayland = "off"` / コンポジタ非対応・同意なし |
| --- | --- | --- | --- |
| Wayland アプリ | 利用可能 | 利用可能（制限なしの接続。リスク大） | 非対応 |
| Xwayland アプリ | 利用可能（X11 アプリ間の隔離なし） | 利用可能 | 非対応 |
| 音声再生 | 利用可能（PipeWire の security context 対応が前提） | 利用可能 | 非対応 |
| 音声録音 | 制限付き（`audio = "full"` と認可が必要） | 制限付き（同左） | 非対応 |
| クリップボード・DnD | 制限付き（フォーカス規則に従い、フォーカス中のゲストアプリがホストのクリップボードを読める） | 利用可能 | 非対応 |
| IME（Wayland） | 利用可能（`text-input-v3` 対応コンポジタ） | 利用可能 | 非対応 |
| IME（X11 アプリ向け） | 制限付き（`fcitx5` / `ibus` の中継設定が必要。M5） | 制限付き | 非対応 |
| 通知 | 利用可能（サニタイズ・レート制限あり） | 同左 | 非対応（`portal = false` 時） |
| URL・ファイルを開く | 利用可能（許可スキーム・領域内のみ） | 同左 | ホストの Desktop Portal が無い場合は非対応 |
| 画面共有（画面キャプチャ） | 非対応 | 非対応（利用者責任） | 非対応 |
| カメラ・Bluetooth・印刷 | 非対応 | 非対応 | 非対応 |
| アクセシビリティ（AT-SPI） | 非対応 | 非対応 | 非対応 |
| `xdg-desktop-portal` 全般 | 制限付き（§10.2 の 3 インターフェースのみ） | 同左 | 同左 |

注: `audio = "full"` では PipeWire 経由でカメラ・画面キャプチャのノードに到達し得るが、動作は保証せず、上表では非対応のままとする。

各ホスト・コンポジタの具体的な状態は §1.6 の `compat.toml` に記録する。


---

# Subspace 仕様書 — デバイス・GPU・ネットワーク

> **節:** §11　**決めること:** デバイスクラス・GPU・ネストされたサンドボックス・ネットワーク　**関連クレート:** subspace-daemon　**マイルストーン:** M2〜M5  
> 記法・用語・正本の対応: `00-index.md`

## 11. デバイス・GPU・ネットワーク

### 11.1 デバイスクラス

| クラス | 公開ノード | 認証（Action） | 備考 |
| --- | --- | --- | --- |
| `gpu` | `/dev/dri/renderD*`、存在時 `/dev/kfd`、`/dev/ntsync` | 不要 | `card*` は公開しない。`LimitNOFILE=1048576`。DRM ドライバのカーネル攻撃面を共有する（§3.5） |
| `fuse` | `/dev/fuse` | 不要 | AppImage 等 |
| `kvm` | `/dev/kvm` | 不要 | Android エミュレータ・QEMU |
| `input` | `/dev/input`、`/dev/hidraw*` | `device.input`（管理者） | ホストの全入力イベントを読める（キーロガー相当）。**ゲームパッド・Steam Input もこのクラスで扱う** |
| `uinput` | `/dev/uinput` | `device.uinput`（管理者） | ホストへキー入力を注入できる |
| `usb` | `/dev/bus/usb`、`ttyUSB*`、`ttyACM*` | `device.usb`（管理者） | 実機デバッグ |

- 各クラスは `DeviceAllow=` と nspawn の bind を daemon が構築する。各クラスの認可は §6.5 に従う。`classes` が空でなければ `/run/udev/data` を ro bind する。
- 既定のクラスはプロファイルで決まる（§5.1: `integrated` = `gpu`、`isolated` = なし）。`new` の概要表示と `info` に実効構成を示す。
- ホスト GID（`render` `video` `input` `kvm` 等）と同値の補助グループ `host-<name>` を §9.2 の方式で追加してユーザーを所属させる。`isolated` ではグループが写像されないため、world-accessible なノードのみ対象。
- ゲームパッド専用クラスは初期実装に含めない。個別のデバイスのみを公開する細粒度クラスは §14 M6 の対象とする。

### 11.2 GPU ドライバ

- **AMD / Intel:** ゲストの Mesa・Vulkan ICD を使う。世代差は `doctor` で検査する。
- **NVIDIA:** `/etc/cdi/nvidia.yaml`（または `/var/run/cdi/`）を daemon が準拠パーサで読む。対応: `deviceNodes`、`mounts`、`env`、および `createContainer` フックのうち `update-ldcache` と `create-symlinks`（generator が同等処理を行う）。**未対応の要素・フックはエラーにする（黙って無視しない）。** ユーザー空間ライブラリは `gpu-driver/` として ro bind する。
- **ライブラリ解決:** provision 時に静的ファイル `/etc/ld.so.conf.d/50-subspace.conf`（`/run/subspace/gpu-driver/lib*` を列挙）を配置し、ゲスト内の `subspace-ldconfig.service` が `gpu-driver/` の存在時のみ起動時に `ldconfig` を実行する。`LD_LIBRARY_PATH` は使わず、ホストとゲストのライブラリを混在させない。Vulkan ICD・EGL vendor は `VK_DRIVER_FILES` / `__EGL_VENDOR_LIBRARY_DIRS` を NVIDIA 利用時のみ generator が設定する。32bit が CDI に含まれない場合は `doctor` が警告する（Steam 用）。

### 11.3 ネストされたサンドボックス

Steam（Pressure Vessel）と Chromium / Electron は、ゲスト内でさらに非特権 userns を作る。`doctor` が以下を検査し、解決手順を示す: ホストの AppArmor `kernel.apparmor_restrict_unprivileged_userns`、SELinux の制限、`user.max_user_namespaces`、`/dev/shm` 容量（実効値は §5.2。`gpu` クラス有効時に 2G 未満なら警告）、`vm.max_map_count >= 1048576`。

### 11.4 ネットワーク

| モード | 動作 |
| --- | --- |
| `pasta`（既定） | 独立 netns に pasta を接続。ゲスト内で待受けたポートは**ホストのループバックアドレスのみ**へ自動転送（TCP/UDP、IPv4/IPv6）。外部インターフェースへの公開は `[network].expose` で明示したポートに限る（`network.expose` 認可）。ゲストからホストの loopback への到達は**既定で不可**で、`[network].host_access` で許可したポートのみ `host.subspace.internal` に到達できる（個別ポートは `network.host-access`、全ポートは `network.host-access-all` 認可。実装は pasta の namespace → init 方向の転送または host-loopback マッピングで、方式は〔M0〕で確定）。DNS は pasta の転送アドレス（固定値。〔M0〕）。LAN のブロードキャスト探索は届かない。ホスト側でポートが使用中の場合は転送せず、`ports` と `doctor` に表示する |
| `host` | ホスト netns を共有（明示 opt-in・`network.host` 認可）。LAN 探索・マルチプレイがそのまま動くが、ホストの全ポートと抽象 UNIX ソケットが露出する。`doctor` と `start` 時の表示が警告する |

- **可視化:** `ports [<m>]`、`info`、`ps --ports` は、pasta による自動転送ポート（ループバックのみ）、`expose` で外部へ公開されているポート、`host_access` で許可したホスト loopback ポートを区別して表示する。`host` モードでは「ホストの netns を共有しており、ホストの全ポート・抽象 UNIX ソケットに到達可能」と表示する。起動時にもモードと公開状態を 1 行で表示する（`-q` で抑止）。
- ゲストのアウトバウンド通信（インターネット・LAN・リンクローカル・クラウドメタデータ）は制限されない（§3.4 区分 C）。ゲストの netns は init の userns が所有するため、ゲスト内の root も経路・ファイアウォールを変更できない。


---

# Subspace 仕様書 — 診断

> **節:** §12　**決めること:** `doctor` と `info`　**関連クレート:** subspace-cli　**マイルストーン:** M1  
> 記法・用語・正本の対応: `00-index.md`

## 12. 診断（`subspace doctor` / `subspace info`）

### 12.1 `doctor`（環境と整合性の診断）

`error` / `warn` / `info` の 3 段階で原因と解決コマンドを示す（`--json`）。`--fix` の範囲は §7.2。互換性マトリクス（§1.6）の状態（動作確認済み / 制限付き / 未検証 / 非対応）をホストの環境ごとに表示する。

| カテゴリ | 検査 |
| --- | --- |
| 基盤 | カーネル・systemd 版、cgroup v2、ストア種別と空き容量（ループバック時はホスト FS の余裕）、`pasta` の有無、btrfs simple quota、idmapped mount の可否（`isolated` の事前診断）、SELinux / AppArmor の状態 |
| 信頼境界 | プロファイル別の実効権限表示、`direct` / `host` / `audio full` / `ssh_agent` / `host_access` 等の有効な緩和設定の一覧、`verify = off` の警告、ポリシーファイルの所有者・権限、到達不能な許可（§5.3）、ストア・ランタイムの権限（§4） |
| GUI・音声 | コンポジタの `wp_security_context_v1` 対応、PipeWire security context、ゲスト Xwayland と socket、Desktop Portal の有無 |
| GPU・デバイス | `renderD*` 権限、`/run/udev/data`、補助グループ整合、Mesa / Vulkan ICD（32bit 含む）、NVIDIA CDI、`/dev/ntsync` |
| サンドボックス | AppArmor / SELinux の userns 制限、`vm.max_map_count`、`LimitNOFILE`、`/dev/shm` |
| ロケール・ネット | ホスト `LANG` に対応するゲストロケール、ゲスト DNS、`host` モード警告、ポート競合 |
| リソース | `memory_max` の合計とホストメモリの余裕、`shm_size` と `memory_max` の整合 |
| イメージ | ベースの経過日数、発行元の確認結果（署名 / pin / 未確認）、未確認イメージの受け入れ記録、`pin` の日付 |
| 整合性 | agent とホストの版差、中断された `.partial` / `.deleting`、`--ephemeral` の残骸（`.#…`）、残存マウント、`retained` の一覧 |

### 12.2 `info <m>`（特定マシンの実効設定）

`doctor` は環境の診断、`info` は 1 つのマシンの実効設定の確認と役割を分ける。設定値の由来（`default` / `machine.toml` / `policy` / `profile` / `pending-restart`）を併記する。

```text
$ subspace info dev
dev   running (2h 14m)                                   [integrated]
  隔離       UID 隔離なし。ゲスト root = ホスト root と同一番号（capability は userns 内）
             悪意あるコードの実行には不適。信頼できるコード用
  イメージ   ubuntu:24.04   base ubuntu-24.04-3f9a1c0d2b7e   発行元: 未確認（利用者承認 2026-09-01）   経過 41 日
  HOME       永続 (home subvolume, 3.2 GiB)   スナップショット 2 件   最終 export: なし
  資源       memory_max 75% → 11.9 GiB (default)   tasks_max 32768 (default)   shm 2.9 GiB (default)
  デバイス   gpu (profile)
  bind       /home/alice/work  rw  always   ← 書き込み可能: ホスト側ツールの実行に影響し得る
  ネットワーク pasta   転送: tcp:3000, tcp:5173 (loopback)   公開: なし   host_access: なし
  統合       wayland=security-context  audio=playback  ssh_agent=off  git_credential=[github.com]
  GUI/音声   Wayland: 利用可能   音声再生: 利用可能   録音: 非対応（audio=full が必要）
  付与権限   git-credential.grant:github.com (alice, 2026-09-01T10:00:00Z)
  保留       なし
```

`info` は、プロファイル、起動状態、使用イメージ、HOME の永続性、公開中のパス（rw / ro、`always` / `once`）、デバイス、ネットワーク（方式・転送・公開）、追加権限（`machine.toml` の `[[grant]]` に基づく、いつ・誰が付与したか）、`link` の入口、`pending-restart` の差分、GUI・音声・IME・Portal の機能別状態（§10.6）を表示する。`--json` は同じ内容を `{"schema":1,…}` で返す。`new` の作成前概要は `info` と同じ項目を使う。


---

# Subspace 仕様書 — テスト・ロードマップ・審議事項

> **節:** §13 §14 §15　**決めること:** テスト・性能目標・ロードマップ・審議事項　**関連クレート:** 全体　**マイルストーン:** M0〜M6  
> 記法・用語・正本の対応: `00-index.md`

## 13. テストと性能目標

| 種別 | 内容 |
| --- | --- |
| 単体・Fuzz | `cargo-fuzz` / `proptest`: IPC デコーダ、`.desktop` サニタイザ、通知サニタイザ、TOML・スキーマ移行、パスポリシー、tar 展開、URL 許可判定（類似ホスト名・ポート・不正 URL・userinfo・リダイレクト）、署名バンドルの検証 |
| セキュリティ | symlink 差し替え競合（src・dst）、禁止パス（`~/.ssh`、ドット付き、`/etc`）の bind 拒否、別 UID からのソケット接続拒否、サブマウント非漏洩、`isolated` の idmapped 所有権と UDS 到達性、**idmapped mount が使えない環境で `chown` へ落ちず失敗すること**、Polkit 差分認可と **Action 間で承認が再利用されないこと**、署名検証失敗時に停止すること、発行元を確認できないイメージの同意なし拒否、`pin` 不一致時の同意フロー、`.subspace` の未信頼ディレクトリ無視、ポリシーファイルの権限不備での拒否、展開爆弾の遮断、`OpenFile` の実行形式拒否、通知の偽装・レート制限、`/run` 配下のユーザー所有ディレクトリ経由で root が書かされないこと（symlink 差し替え）、bind の `nosuid,nodev`（ゲスト root が作った setuid-root ファイルがホストで無効）、偽の `agent.sock` に対して端末 fd を渡さず不正な fd を拒否すること、`mailto:` の `attach` 除去 |
| 異常系 | 起動途中の daemon / ゲスト異常終了、`rm` と `start` の同時実行、壊れた / 未知スキーマの `machine.toml`、展開中の容量不足、bridge・agent の版不一致、bind 対象の差し替え、複数マシンの同一資源の同時要求、**`new` / `pull` / `provision` / `export` の任意の段階での `Ctrl+C` と SIGKILL 後の回収と再試行**、daemon の再起動中にゲストが動き続けること、ENOSPC |
| データ整合 | `snapshot` と `export --live` の rootfs・HOME の同時刻整合、`restore` 前の安全用 snapshot、`rm` の削除範囲（`--keep-home` を含む）、`import` の権限が自動有効にならないこと |
| CLI 契約 | 終了コード（`run` のゲスト値と `125`、`--status-fd`）、`--json` の schema、標準出力と標準エラー出力の分離、`--dry-run` が変更しないこと、`--help` / man / 補完の整合 |
| VM 統合 | QEMU 上で実 systemd・btrfs・machined により各ディストロの provision・作成・起動・bind・snapshot・export / import 往復・削除を検証。ホスト systemd 255 〜 最新とホスト互換性マトリクス（§1.6）の動作確認済み環境を行列に含める |
| GUI E2E | ヘッドレスコンポジタ（`weston` / `sway`）で Security Context、Xwayland（MIT-SHM）、XWM（フォーカス・クリップボード）、通知、URL 起動を検証 |

各テストは要件 ID（§17）に対応づける。

### 13.1 性能目標

**測定条件を固定したうえで目標を評価する。** 基準環境と測定手順は `bench/` に公開し、リリースごとに実測値と環境を記録する。

| 項目 | 基準環境 |
| --- | --- |
| ハードウェア | x86_64、物理 8 コア以上、RAM 16 GiB 以上、NVMe SSD |
| OS | Linux 6.12 LTS、systemd 257、ネイティブ btrfs（ループバックは別系統で測定）、`pasta` の版を記録 |
| 設定 | CPU governor を `performance` に固定、ホストはヘッドレス最小構成（GUI なし）、他の負荷なし |
| 記録項目 | CPU・メモリ・ストレージ・カーネル・systemd・btrfs・pasta の各版、ホストの設定 |
| 測定方法 | 試行 1000 回（ウォームアップ 100 回を除く）、キャッシュ温存、p50 / p95 / p99 / 最大値を集計。測定スクリプトと生データを公開 |

| 指標 | 区分 | 目標・測定条件 |
| --- | --- | --- |
| Warm `run <m> -- true` | **合否基準** | CLI プロセス起動から終了コード取得まで。p50 5 ms / p95 15 ms。内訳（exec・接続・agent の spawn・子の完了）を別計測 |
| コールド起動 → 最初のコマンド | **合否基準** | 4 秒以内（ベースイメージ取得済み、停止中マシンの `start`） |
| `new`（ベース済み） | 参考ベンチマーク | snapshot + finalize の所要時間を計測・公開する。合否には用いない。計測対象は完成までの全段階 |
| 初回 provision | 参考ベンチマーク | 目標なし。ディストロ別・ネットワーク条件別の所要時間と失敗率を公開する |
| 常駐 RSS | 〔M0〕で確定 | 〔仮〕agent exec コア 3 MB、bridge 10 MB、agent `dbus` はオンデマンド 10 MB |

性能改善のために、暗黙のフォールバック、整合性の弱い保存処理、失敗時に回収できない一時データを導入しない。

## 14. ロードマップ

ストレージ・ネットワーク・GUI を同時に作り始めず、層ごとに不具合を切り分けられる順序とする。各マイルストーンに、テスト可能な**完了条件**と**復旧条件**（失敗・中断時に満たすべき状態）を定める。M1 〜 M3 は開発者プレビュー、M4 で GUI を含む公開、M5 で 1.0 候補とする。

### M0 — 技術検証（Go / No-Go）

| 検証 | 合格基準 | 不合格時の方針 |
| --- | --- | --- |
| UID モデル | `integrated`: Steam（Pressure Vessel）、Chromium、bwrap、GPU、FUSE。`isolated`: `--private-users-ownership=map` での idmapped bind の読み書き、UDS の到達性と `SO_PEERCRED`、**idmapped mount が使えないときに `chown` へ落ちず失敗する** | フォールバックせず、プロファイル仕様を見直す |
| Security Context | 主要コンポジタの対応一覧、PipeWire security context（再生のみ・録音は Portal）、ゲスト Xwayland で MIT-SHM | 非対応は明示同意の `direct` / `audio full` のみ |
| `host/` ディレクトリ bind とマウント伝播 | daemon のホスト側 mount が稼働中のゲストへ見える（`direct` Wayland の再 bind） | ソケット単位の fd 転送プロキシ |
| bind の適用 | nspawn が `/proc/<pid>/fd/<N>` source を保持、または稼働中 `move_mount` が成立 | 起動後適用に統一 |
| pasta 連携 | 事前 netns + `--network-namespace-path`、DNS、ループバック限定転送、`host_access` の実現方式と `host.subspace.internal`、UDP・IPv6 | `--network-veth` + NAT（不合格時のみ採用する代替案。採用する場合は §2 D09 を変更する） |
| transient unit | `--keep-unit` 時の cgroup 構造、`machinectl shell`、journal 連携、停止時の `KillMode` が stock unit と同等 | 静的 `subspace@.service` + `/run` drop-in（同上。§2 D06） |
| Warm Path と cgroup | p50 5 ms（基準環境）、`clone3` + `cgroup.kill` による `ps` / `kill` | 目標値を再設定 |
| ループバック btrfs | 書込み性能、ENOSPC 時の挙動、TRIM、`NOCOW` の効果、`cgroup.freeze` による snapshot の整合 | ネイティブ btrfs 限定 |
| provision | 4 ディストロで冪等に成功。**再現性、中断・失敗後の復旧、残骸の回収**を検証し、所要時間と失敗率を計測 | 対象ディストロを絞る |
| 署名 | 4 ディストロの上流イメージで利用可能な署名の有無と検証経路を調査し、`images.toml` の署名ポリシーを確定 | 署名のないものは `pin`、それもなければ同意のフローで扱う |
| LSM | SELinux（enforcing）・AppArmor での起動・bind・ネスト userns | 要件と回避手順を `compat.toml` と `doctor` に記載 |
| Polkit | `pkttyagent` での端末認証、Action 分割時に承認が再利用されないこと、`details` の表示 | Action の粒度を見直す |
| systemd 版行列 | 255 〜 最新で上記が成立。最低版を確定 | 最低版を引き上げる |
| Xwayland と XWM | ゲスト内 rootless Xwayland + `xwm` で、主要コンポジタ上の X11 アプリのフォーカス・配置・クリップボード・DnD・IME が成立する。`xwayland_shell_v1` の要否を確認 | コンポジタ別に `direct` を案内、または X11 非対応とする |
| root 実行経路 | machined の `OpenMachineShell` で `run -u root` が成立する（cgroup 配置・終了コード・環境変数・`isolated`）。`ps` / `kill` と対応づけられる | ゲスト内 root 専用の socket-activated サービス（§8.2） |
| Polkit `_keep` の範囲 | `unix-process` subject で、別々の CLI 起動をまたぐ再利用が成立するか | 対話シェル運用を docs に記載（§6.2） |
| 起動時の rootfs 書き込み | §8.7 の引数で、起動前後に `rootfs` の btrfs generation が変わらない。`--timezone=bind`・`/dev/shm` の `--tmpfs`・`idmap` の挙動 | 引数を見直す。避けられない書き込みは原則 9 の例外として明記する |
| OCI 署名と pin | 4 ディストロの署名の有無、`pin` で取得できる digest 参照（マルチアーキ）と更新手順 | 署名のないものは pin + 同意のフローで扱う |
| ホスト互換性 | §1.6 の検証対象で結果を `compat.toml` に記録 | 状態を「制限付き」「非対応」に更新 |

### M1 — 最小コア（Ubuntu 24.04・ネイティブ btrfs・`integrated`）

- 範囲: 1 ディストロ・1 ストレージ方式・1 プロファイルに限る。`setup`（ネイティブ btrfs のみ）、`new`（`--profile integrated`）、`start` / `stop` / `restart` / `rm`、`run`、`ps` / `kill` / `logs`、`ls`、`info`、`doctor`（基盤・整合性・信頼境界）、`image pull` / `provision`。
- 基盤: daemon（Polkit・状態機械・ジョブ管理）、btrfs ストア、取得・署名検証・provision、transient unit、agent と Warm Path、`pasta`（アウトバウンドとループバック転送）、永続 HOME、進捗表示・中断・`.partial` の回収、終了コードとエラー契約。
- **完了条件:** CLI 用途（作成・起動・実行・停止・削除）が動作する。Warm `run` と コールド起動が性能目標（基準環境）を満たす。セキュリティ境界テスト（認可・署名・パス）と中断・異常系テスト（任意段階の `Ctrl+C` / SIGKILL 後の再試行）に合格する。マシン生成時間は合否に含めない。
- **復旧条件:** 失敗・中断した `new` が `.partial` を残さず、または `doctor` で回収でき、通常のマシンとして現れない。`rm` の途中中断が `.deleting` として回収される。
- GUI・GPU・bind・スナップショットはまだ含めない。

### M2 — 共有・隔離・資源

- `bind` / `unbind`、同一パス bind と cwd 確認、ポリシー（`policy.toml`・`policy.d`）、`expose` / `host_access` / `ports`、リソース制限の既定値と検証、`isolated` プロファイル（idmapped bind）、ループバック btrfs（`--store loopback`）、`rename`、`use` / `.subspace` 信頼、Debian の provision、`device`（`fuse` / `kvm`）。
- **完了条件:** M0 の UID モデル検証が `isolated` を含めて成立し、bind のセキュリティテスト（symlink 競合・禁止パス）と `isolated` の UDS 到達性テストに合格する。リソース既定値が起動時に算出され `info` に表示される。ループバックで ENOSPC を安全に扱う。
- **復旧条件:** bind 適用中の daemon 異常終了後に残存マウントを回収できる。ENOSPC 後にストアが整合する。

### M3 — ストレージ運用

- `snapshot` / `snapshot restore` / `clone` / `export`（`--live`・`--encrypt`）/ `import` / `--ephemeral`、`retained`、`auto_stop` と keepalive、`disk_max`、ENOSPC ガード、Arch・Fedora の provision、破壊的操作の確認・`--dry-run`。
- **完了条件:** データ整合テスト（`export --live` と `snapshot` の同時刻整合、`restore` の安全用 snapshot、`rm` の範囲）と往復テスト（`getfacl` / `getfattr` / `getcap` の差分ゼロ）に合格する。
- **復旧条件:** `export` 失敗時に一時 snapshot と `.partial` が残らない。`restore` 失敗時に元の状態へ戻せる。

### M4 — GUI 基礎

- bridge、Security Context、ゲスト内 Xwayland と XWM、`gpu`（AMD / Intel の render node）、音声（再生）、通知・Settings・OpenURI、`link` / `launch`（失敗診断を含む）、アプリ自動公開、GUI E2E、`autostart`、機能対応表（§10.6）と互換性マトリクスの更新。
- **完了条件:** 4 ディストロで GUI アプリ（Wayland・X11）が動作する。対応コンポジタが `compat.toml` に動作確認済みとして記録される。
- **復旧条件:** bridge の異常終了・コンポジタの再起動後に再登録でき、CLI 用途が影響を受けない。

### M5 — ゲーム・開発統合

- NVIDIA（CDI）と `/dev/ntsync`（AMD / Intel の `gpu` は M4）、`steam` レシピ、`input` `uinput` `usb`、SSH agent・Git 認証、`audio full`、IME 中継、ネスト sandbox の診断。
- **完了条件:** Steam・Chromium・実機デバッグが動作する。各権限の Action が分割され、承認が相互に再利用されない。

### M6 — 将来検討

- rootless 化: `systemd-nsresourced` / `systemd-mountfsd`（`PrivateUsers=managed`）で root デーモンを不要にする。
- `vm` プロファイル: `systemd-vmspawn` による強隔離（GPU は virtio-gpu）。
- ベンダー署名（cosign / sigstore）の検証対象の拡大、ディストロ署名付きリポジトリからの bootstrap（debootstrap・pacstrap・`dnf --installroot`）による provision、dm-verity 付き DDI。
- アプリ単位の Security Context（ウィンドウ単位のサンドボックス）。
- ゲストのアウトバウンド通信の制限（LAN・リンクローカルの遮断など）。
- 細粒度デバイスクラス（ゲームパッド単位の公開、カメラ）。

## 15. 審議事項

実装前に結論を出す、または M0 で確定する論点。

| 論点 | 現方針 | 確定方法 |
| --- | --- | --- |
| `isolated` の GPU・デバイス対応範囲 | world-accessible な render node と `fuse` のみ。既定のクラスはなし | M0 で `isolated` の対応範囲を測り、必要なら拡張 |
| `isolated` の idmapped bind | UDS・デバイスノードの権限検査が idmap を通して成立する想定。nspawn の bind オプション（所有者写像）の具体名と挙動を確認 | M0（カーネル版・FS 別） |
| `host_access` の実現方式 | pasta の namespace → init 方向の転送、または host-loopback マッピング | M0 |
| `sandbox_engine` / Action ID の識別子 | `io.github.<org>.subspace`。公開リポジトリ確定時に固定 | 公開時 |
| PipeWire の録音分離 | security context で再生のみ許可、録音は Portal 承認 | M0（PipeWire・WirePlumber の版別） |
| ホスト側マウントの伝播 | `host/` の rbind 経由で `direct` Wayland の再 bind が反映される | M0。不可ならソケット単位プロキシ |
| 上流イメージの供給 | ベンダー公式レジストリのみ。取得レート制限・可用性は利用者側の問題 | `policy.toml` でミラー指定を許可 |
| 上流イメージの署名 | 既定は `verify = "required"`。署名の提供状況はディストロにより異なり、提供されないものは `pin`（Subspace 同梱の digest）で発行元を確認し、`pin` もないものは digest と取得元を表示して利用者が同意した場合のみ受け入れる | M0 で 4 ディストロの署名の実態を調査し `images.toml` を確定。M6 で対象拡大 |
| provision の再現性 | 上流 digest とレシピ digest をキーとするが、パッケージ版の完全再現は保証しない | `image.json` に導入パッケージ一覧を記録 |
| CDI の対応範囲 | `deviceNodes` / `mounts` / `env` / 2 種のフック。他はエラー | M5 で実機（複数世代）を検証 |
| Xwayland の識別単位 | ゲスト内 X11 は単一 security context。アプリ別識別は非対応 | M6（アプリ単位 Security Context） |
| 最低 systemd 版・カーネル版 | systemd 255、カーネル 6.7（simple quota）。機能検出で不足すれば明示的に失敗 | M0 の版行列 |
| SELinux / AppArmor | 要件と回避手順を `doctor` が案内 | M0 |
| ゲストのアウトバウンド制限 | 提供しない（§3.4 区分 C）。ゲストは LAN・リンクローカルへ到達可能 | M6 |
| 性能の基準環境 | 基準環境（§13.1）で測定・公開 | M0 で最初の実測を公開 |
| X11 の XWM | `subspace-agent xwm`（xwayland-satellite 方式） | M0 |
| `run -u` の経路 | machined の `OpenMachineShell` | M0 |
| Polkit `_keep` の範囲 | `unix-process` subject。CLI 起動をまたぐ再利用は成立しない可能性がある | M0 |
| nspawn 起動時の rootfs 書き込み | §8.7 の引数で書き込みなし | M0 |


---

# Subspace 仕様書 — 契約

> **節:** §16　**決めること:** IPC・ファイル形式・エラーコード・Polkit 定義・JSON 出力　**関連クレート:** subspace-proto　**マイルストーン:** M1  
> 記法・用語・正本の対応: `00-index.md`

## 16. 契約（IPC・ファイル形式・エラー）

この章は、実装の入出力契約の正本である。型は `subspace-proto` と `subspace-config` の Rust 型として実装し、JSON Schema（`data/schemas/*.schema.json`）をその型から生成する（CI で再生成し、差分がないことを検査する）。未知のフィールドは拒否する（`deny_unknown_fields`）。フィールドを追加するときは `schema` を上げる。

### 16.1 IPC 共通

- 形式: varlink 互換。メッセージは JSON オブジェクト 1 つ + NUL（`\0`）。fd は同じ `sendmsg` の `SCM_RIGHTS` で渡し、`parameters` 内では fd の添字（`{"fd": 0}`）で参照する。
- 要求: `{"method": "<ifc>.<Method>", "parameters": {…}, "more": true, "oneway": false}`。`more` が真なら複数の応答（進捗など）を受け付ける。
- 応答: `{"parameters": {…}, "continues": false}`。
- エラー: `{"error": "<ifc>.Error", "parameters": {"code": "E_…", "message": "…", "target": "…", "cause": "…", "remedy": "…", "retryable": false}}`。`code` は §16.7。
- 進捗（`more` 応答）: `{"event": "progress", "stage": {"index": 3, "total": 6, "name": "provision"}, "state": "running", "detail": "…", "elapsed_ms": 192000}`。
- 版交渉: 接続直後に `Hello` を 1 回呼ぶ。`{"versions": [1], "client": "subspace-cli <ver>"}` → `{"version": 1, "peer": "subspaced <ver>"}`。共通の版がなければ `E_PROTO_VERSION`。agent の版が古い場合は `stale` として `ls`・`ps` に表示する。
- 取消: ジョブ（`more` を伴う長時間処理）は接続の切断で取り消す（§7.5）。明示的な取消は `Daemon.Cancel`。
- ピア識別: daemon・bridge・agent とも `SO_PEERCRED` と `SO_PEERPIDFD` で呼び出し元を確認する（§6.4(7)）。
- 上限: 1 メッセージ 1 MiB（超過は切断）、1 メッセージあたり fd 4 本まで。

### 16.2 インターフェースとメソッド

インターフェース名の接頭辞 `<id>.` は省略する。認可は §6.5。

**`Daemon`（`/run/subspace/subspaced.sock`）**

| メソッド | 主な parameters → 結果 | more | 認可 |
| --- | --- | --- | --- |
| `Hello` | §16.1 | — | なし |
| `Setup` | `{store, size?, prealloc?, check?, uninstall?}` → `{store, path}` | ○ | `store.setup` |
| `MachineNew` | `{name, image, profile, with[], devices[], binds[{fd, ro}], net, home?, set{}, allow_unsigned, start, dry_run}` → `{machine}`（`dry_run` は計画を返す） | ○ | `machine.create-*` と差分ごとの Action |
| `MachineClone` | `{src, dst, snapshot?, profile?}` → `{machine}` | ○ | 同上 |
| `MachineStart` `MachineStop` `MachineRestart` | `{names[]}` または `{all: true}` → `{results[]}` | ○ | 所有者照合 |
| `MachineRemove` | `{name, keep_home, force, dry_run}` → `{plan}` または `{removed}` | ○ | 所有者照合 |
| `MachineRename` | `{old, new}` | — | 所有者照合 |
| `List` `Info` `Ports` | `{all_users?}` `{name}` `{name?}` → §16.8 | — | 所有者照合（`--all-users` は管理者） |
| `ConfigGet` `ConfigSet` `ConfigUnset` | `{name, key, value?, dry_run}` → `{value, effective, source, pending_restart}` | — | 差分に応じた Action |
| `BindAdd` `BindRemove` | `{name, src_fd, dst, ro, once}` `{name, dst}` | — | 所有者照合（ドット付きは `bind.hidden-path`） |
| `DeviceAdd` `DeviceRemove` `DeviceList` | `{name, class}` | — | §6.5 |
| `LinkAdd` `LinkRemove` | `{name, kind, link_name, target}` | — | 所有者照合 |
| `SnapshotCreate` `SnapshotList` `SnapshotRemove` `SnapshotRestore` | `{name, snap?, label?, only?, safety, dry_run}` | ○ | 所有者照合 |
| `Export` `Import` | `{name, file_fd, live, no_home, encrypt}` `{name, file_fd, new_identity, remap_owner}` | ○ | `Import` は権限ごとに認可 |
| `ImageList` `ImagePull` `ImageProvision` `ImageLoad` `ImageRemove` `ImagePrune` | §7 の同名コマンドに対応 | ○ | `image.provision*` |
| `RetainedList` `RetainedRemove` | `{id}` | — | 所有者照合 |
| `RecipeApply` | `{name, recipe}` | ○ | `recipe.apply-*` |
| `ExecAs` | `{name, user, cwd?, env[], tty, argv[]}` → `{session, pty_fd?}`、イベント `exit` | ○ | `machine.root-exec-*` |
| `Doctor` | `{machine?, fix?, dry_run}` → §16.8 | ○ | `fix` は所有者照合 |
| `Logs` | `{name, follow, lines, audit}` | ○ | 所有者照合 |
| `Cancel` | `{job}` | — | 所有者照合 |

**`Agent`（`ctl/agent.sock`。ゲスト内）**

| メソッド | 主な parameters → 結果 | 備考 |
| --- | --- | --- |
| `Hello` | §16.1 | 版差は `stale` |
| `Exec` | `{cwd?, env[], argv[], tty, detach, rows?, cols?}` + fd（TTY でない stdin / stdout / stderr）→ `{session, pty_fd?}` | ホストの TTY の fd は渡さない（§8.2） |
| `Wait` | `{session}` → イベント `exit{code, signal}` | `more` |
| `Ps` | `{}` → `{sessions[{id, pid, argv, started, state, detached}]}` | |
| `Kill` | `{session, signal?, tree?, force?, force_after_ms?}` | §8.3 |
| `Shutdown` | `{}` | 停止要求（§8.1） |

**`Bridge`（`host/portal.sock`。ゲスト → bridge）**

| メソッド | parameters → 結果 | 備考 |
| --- | --- | --- |
| `Notify` `CloseNotification` | `org.freedesktop.Notifications` 相当（サニタイズ後） | §6.4(9) |
| `SettingsRead` `SettingsReadAll` | `{namespace, key}` → 値 | §10.2 |
| `OpenUri` `OpenFile` | `{uri}` / `{path}` + fd | §6.4(10) |
| `GitCredentialGet` | `{url}` → `{username, password}` | `get` のみ（§6.4(6)） |
| `AppsChanged` | ゲストアプリ一覧の再走査要求 | §10.3 |

bridge は daemon の `MachineStart`（`autostart = "login"`）と `RebindWayland`（`direct` の再 bind 依頼。所有者照合）を呼ぶ。

### 16.3 `boot.json`

`boot/boot.json`（ゲストの generator が読む）。daemon が `Preparing` で root 所有ディレクトリへ書く。schema 1。

```json
{
  "schema": 1,
  "machine": "dev",
  "profile": "integrated",
  "user": {"name": "alice", "uid": 1000, "gid": 1000, "shell": "/bin/bash", "home": "/home/alice"},
  "host_groups": {"render": 105, "video": 44, "input": 97, "kvm": 108},
  "map_range": null,
  "locale": {"lang": "ja_JP.UTF-8", "lc": {}},
  "wayland": {"mode": "security-context", "display": "/run/subspace/host/wayland-0"},
  "x11": {"enabled": true, "display": ":1000"},
  "audio": "playback",
  "ssh_agent": false,
  "git_credential": ["github.com"],
  "gpu": {"classes": ["gpu"], "driver": "guest", "cdi": null},
  "env": {"pass": {"EDITOR": "vim"}, "set": {}},
  "ime": "wayland"
}
```

- `host_groups` は §9.2 の `host-<name>` 補助グループの元になる GID。有効なデバイスクラスに対応するものだけを含める。
- `map_range` は `isolated` のとき `{"start": <割り当て先頭>, "size": 65536}`、`integrated` では `null`。
- `env.pass` の値は起動時のホストの値。環境変数の優先順位は §8.4。

### 16.4 メタデータファイル

**`images/<name>-<key12>/image.json`**（schema 1）

| キー | 型 | 内容 |
| --- | --- | --- |
| `alias` | string | 例 `ubuntu:24.04` |
| `upstream` | object | `{registry, ref, digest}` |
| `trust` | object | `{method: "signature" \| "pin" \| "unsigned-accepted", signer?, issuer?, accepted_by?, accepted_at?, previous_digest?}` |
| `provision` | object | `{recipe, recipe_digest, key, guest_abi, built_at, subspace_version}` |
| `packages` | array | `[{name, version}]` |

**`snapshots/<snap>/meta.json`:** `{schema, name, label, created_at, targets: ["rootfs", "home"], consistency: "crash-consistent" | "stopped", kind: "user" | "pre-restore" | "live-export", exclusive_bytes}`

**`retained/<id>/meta.json`:** `{schema, id, from_machine, owner: {uid, gid, user}, profile, removed_at, size_bytes}`

**`manifest.json`（`export` アーカイブ）:** `{schema, name, profile, owner: {uid, gid, user}, uid_range, created_at, subspace_version, image: {alias, key, trust}, recorded_config: {devices, network, integration, binds, links}, files: [{path, sha256}]}`。`recorded_config` は参照用で、**取り込んでも権限は有効にならない**（§9.5）。`[[grant]]` は含めない。

**`/run/subspace/<uid>/<m>/state`:** 1 行のテキスト。`Stopped` `Preparing` `Starting` `Running` `Stopping` `Failed` のいずれか。

### 16.5 同梱データファイルの形式

すべて `schema = 1`。未知のキーはエラー。

**`/usr/share/subspace/images.toml`**

```toml
schema = 1

[[alias]]
name      = "ubuntu:24.04"
ref       = "docker.io/library/ubuntu"     # registry を含む完全参照
tag       = "24.04"
provision = "ubuntu"                       # provision/<distro>.toml

[alias.pin]                                # 省略可。Subspace のリリース時点で確認した上流 digest
date    = "2026-12-01"
x86_64  = "sha256:<64 桁の 16 進>"
aarch64 = "sha256:<64 桁の 16 進>"

[alias.signature]                          # 省略可。cosign / Sigstore
identity = "<署名者の identity>"
issuer   = "<発行者>"
```

- `pin` と `signature` のどちらも無いエイリアスは「発行元を確認できない」扱い（§9.1）。

**`/usr/share/subspace/compat.toml`**

```toml
schema = 1

[[host]]
name    = "Fedora Workstation"
state   = "unverified"            # verified | limited | unverified | unsupported
kernel  = ""                      # 確認した版。unverified は空
systemd = ""
desktop = ["GNOME (Mutter)", "KDE Plasma (KWin)"]
notes   = ""                      # limited / unsupported の理由
checked = ""                      # 確認日（YYYY-MM-DD）
```

**`/usr/share/subspace/provision/<distro>.toml`**

```toml
schema    = 1
distro    = "ubuntu"
guest_min_systemd = "255"
packages  = ["systemd", "dbus-user-session", "libpam-systemd", "xwayland", "mesa-vulkan-drivers", "pipewire-pulse", "ca-certificates", "fonts-dejavu-core"]
mask      = ["systemd-networkd.service", "systemd-resolved.service", "systemd-timesyncd.service", "systemd-udevd.service", "NetworkManager.service", "getty@.service"]
units     = []                    # 追加で有効化するユニット
scripts   = []                    # 冪等なスクリプト（実行順）
```

**`/usr/share/subspace/recipes/<name>/recipe.toml`**（ユーザーレシピは `~/.config/subspace/recipes/<name>/recipe.toml`）

```toml
schema     = 1
name       = "steam"
distros    = ["ubuntu", "debian", "arch", "fedora"]
devices    = ["gpu", "input"]     # 必要なクラス。無ければ apply が理由を示して失敗する
kernel_min = "6.7"
script     = "apply.sh"           # 冪等
```

**`~/.config/subspace/trusted.toml`**

```toml
schema = 1

[[dir]]
path  = "/home/alice/work/proj"   # .subspace を信頼したディレクトリ
added = "2026-09-01T10:00:00Z"
```

### 16.6 Polkit の定義

- Action ID は `<id>.<§6.2 の Action>`。`.policy` は `data/` に置き、§6.2 の表から生成する（メッセージは翻訳可能な文字列）。
- `defaults` は §6.2 の認可と再利用の列から決める。

| §6.2 の認可 | 再利用 | `allow_active` |
| --- | --- | --- |
| 管理者 | なし | `auth_admin` |
| 管理者 | 同一 Action に限り 5 分 | `auth_admin_keep` |
| 所有者 | なし | `auth_self` |

- `allow_any` と `allow_inactive` は常に `no`。
- 認可の問い合わせ（`CheckAuthorization`）の `details`: `machine`（マシン名）、`target`（ポート・ホスト・パス・イメージ参照など）、`digest`（差分ハッシュ）、`user`（実行ユーザー。`run -u` のみ）。subject は呼び出し元の `unix-process`（`SO_PEERPIDFD` から構築）。

```xml
<action id="io.github.&lt;org&gt;.subspace.machine.root-exec-integrated">
  <description>Run as root inside a Subspace machine</description>
  <message>Run as root in machine {machine}. The root user has the same ID as the host root and can act on root-owned files in bound directories.</message>
  <defaults>
    <allow_any>no</allow_any>
    <allow_inactive>no</allow_inactive>
    <allow_active>auth_admin_keep</allow_active>
  </defaults>
</action>
```

### 16.7 エラーコード

終了コードは §7.6。`retryable` は同じ操作の再実行で成功し得るか。表示形式は §7.6。

| コード | 終了コード | 意味 | retryable |
| --- | --- | --- | --- |
| `E_USAGE` | 2 | 引数誤り | 否 |
| `E_NAME_INVALID` / `E_NAME_RESERVED` | 2 | マシン名の形式違反 / 予約語との衝突 | 否 |
| `E_PROFILE_REQUIRED` | 2 | `new` でプロファイルが未指定（非対話） | 否 |
| `E_RESOURCE_INVALID` | 2 | 資源設定が許容範囲外（§5.2） | 否 |
| `E_AUTH_DENIED` | 3 | 認可の拒否・取消 | 可 |
| `E_AUTH_REQUIRED` | 3 | 認可手段がない（非対話）。必要な Action を表示する | 可 |
| `E_CONFIRM_REQUIRED` | 3 | 非対話で `-y` がない | 可 |
| `E_POLICY_DENIED` | 3 | `policy.toml` による拒否。規則と例外手順を表示する | 否 |
| `E_LIMIT_MACHINES` | 3 | `machines_per_user` などポリシー上限の超過 | 否 |
| `E_IMAGE_REGISTRY_DENIED` | 3 | `[images].registries` 外からの取得 | 否 |
| `E_IMAGE_UNTRUSTED` | 3 | 発行元を確認できず、同意がない | 可 |
| `E_PERM_AUDIO_RECORD` | 3 | 録音に `audio = "full"` と認可が必要 | 可 |
| `E_NOT_FOUND` | 4 | マシン・スナップショット・イメージが存在しない | 否 |
| `E_BAD_STATE` | 4 | 状態が不正（稼働中・途中状態など） | 可 |
| `E_MACHINE_EXISTS` | 4 | 同名のマシンが存在する | 否 |
| `E_LOCKED` | 4 | 別の操作が排他中 | 可 |
| `E_IMPORT_OWNER_MISMATCH` | 4 | `integrated` のアーカイブの所有者 UID が取り込み先と異なる。`--remap-owner` が必要 | 否 |
| `E_NET_PORT_BUSY` | 4 | ホスト側でポートが使用中 | 可 |
| `E_APP_NOT_FOUND` | 4 | ゲストに `<app-id>` がない | 否 |
| `E_ENV_UNSUPPORTED` | 5 | カーネル・systemd・btrfs などの要件不足 | 否 |
| `E_ENV_IDMAP` | 5 | idmapped mount が使えない（`chown` へ切り替えない） | 否 |
| `E_ENV_USERNS` | 5 | userns が使えない（LSM の制限など） | 否 |
| `E_ENV_NO_STORE` | 5 | `setup` が未実行 | 可 |
| `E_POLICY_FILE_INVALID` | 5 | ポリシーファイルの所有者・権限・内容が不正 | 否 |
| `E_GPU_CDI_MISSING` / `E_GPU_CDI_UNSUPPORTED` | 5 | CDI spec がない / 未対応の要素・フックを含む | 否 |
| `E_GUI_NO_COMPOSITOR` / `E_GUI_BRIDGE_DOWN` | 5 | GUI の接続先がない / bridge が停止中 | 可 |
| `E_STORE_FULL` | 6 | ストアの空きが閾値未満 | 可 |
| `E_QUOTA` | 6 | `disk_max` の超過 | 否 |
| `E_SIG_VERIFY_FAILED` | 125 | 署名検証の失敗 | 否 |
| `E_DIGEST_MISMATCH` | 125 | digest が一致しない（`pin` との不一致を含む） | 可 |
| `E_ARCHIVE_UNSAFE` | 125 | 展開の脱出・上限超過（展開爆弾） | 否 |
| `E_MANIFEST_INVALID` | 125 | `manifest.json` の不整合 | 否 |
| `E_SNAPSHOT_FREEZE_TIMEOUT` | 125 | `cgroup.freeze` が 3 秒を超えた | 可 |
| `E_PROTO_VERSION` / `E_PROTO_STALE_AGENT` | 125 | プロトコル版の不一致 / 旧 agent（再起動を促す） | 否 |
| `E_PROTO_BAD_FD` | 125 | ゲストから受け取った fd の型・個数が不正 | 否 |
| `E_ROOT_EXEC_FAILED` | 125 | `run -u` の経路を開けない | 可 |
| `E_CWD_NOT_BOUND` | 125 | `-w` で指定した cwd が公開されていない | 否 |
| `E_PORTAL_UNSUPPORTED` | 125 | 実装範囲外の Portal 機能 | 否 |
| `E_JOB_CANCELED` | 130 | 中断（`Ctrl+C`・切断） | 可 |

### 16.8 `--json` の出力

すべて `{"schema": 1, …}` の単一オブジェクトを標準出力へ返す。失敗時は `{"schema": 1, "ok": false, "error": {"code", "message", "target", "cause", "remedy", "retryable"}}`。設定値の `source` は `default` / `machine.toml` / `policy` / `profile` / `pending-restart`。

| コマンド | トップレベルのキー |
| --- | --- |
| `ls` | `machines[{name, owner, profile, state, uptime_s, stale, interrupted}]` |
| `info` | `machine`, `state`, `uptime_s`, `profile`, `isolation{uid_isolated, guest_root, summary}`, `image{alias, base, trust, age_days}`, `home{persistent, size_bytes, snapshots, last_export}`, `resources{<key>:{value, effective, source}}`, `devices[{class, source}]`, `binds[{src, dst, ro, scope}]`, `network{mode, forwarded[], exposed[], host_access[]}`, `integration{…}`, `desktop{wayland, audio_playback, audio_record, ime, portal}`, `grants[{action, target, by, at}]`, `links[]`, `pending_restart[]` |
| `ps` | `sessions[{machine, id, pid, argv, started, state, detached, root}]` |
| `ports` | `forwarded[]`, `exposed[]`, `host_access[]` |
| `snapshot ls` | `snapshots[{name, created_at, targets, label, exclusive_bytes, consistency}]` |
| `image ls` | `images[{kind, name, digest, size_bytes, age_days, trust, referenced_by[]}]` |
| `config get` | `{key, value, effective, source}`（`--all` は `items[]`） |
| `doctor` | `checks[{id, category, level, message, remedy, fix}]`, `compat{state, notes}` |
| `retained ls` | `retained[{id, from_machine, removed_at, size_bytes}]` |


---

# Subspace 仕様書 — 要件 ID

> **節:** §17　**決めること:** 要件 ID とテスト・マイルストーンの対応　**関連クレート:** 全体　**マイルストーン:** M1〜M5  
> 記法・用語・正本の対応: `00-index.md`

## 17. 要件 ID とテストの対応

各要件に ID を付け、根拠となる節・決定、テストの種別（§13 の行）、検証するマイルストーン（§14）を対応させる。実装の変更とテストは要件 ID で結びつける（コミット・テスト名に ID を含める）。テスト種別の略号は次のとおり。

| 略号 | 意味 |
| --- | --- |
| U | 単体・Fuzz |
| S | セキュリティ |
| A | 異常系 |
| D | データ整合 |
| C | CLI 契約 |
| V | VM 統合 |
| G | GUI E2E |
| P | 性能 |

### 17.1 実行基盤・状態

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| RUN-001 | 状態遷移は §8.1 の表に従い、各段階の失敗は `Failed` を経て回収され `Stopped` に戻る | §8.1 | A, V | M1 |
| RUN-002 | `start` は冪等で再入可能。起動の最初に前回の残骸を回収する | §8.1 | A | M1 |
| RUN-003 | `rm` と `start` の並行実行は排他で直列化される | §8.1 | A | M1 |
| RUN-004 | daemon の再起動・更新中もゲストは動き続け、daemon は状態を再構築する | §8.1 | A, V | M1 |
| RUN-005 | 起動の前後でゲストの `rootfs` に書き込みが起きない（bind 用の空マウントポイントを除く） | 原則 9、§8.7 | V | M1 |
| RUN-006 | 実行セッションは cgroup 単位で回収される。`kill` の各指定は §8.3 の動作に従う | §8.3 | A, V | M1 |
| RUN-007 | `run -u root` は §8.2 の経路で動作し、認可なしには実行されない | §8.2、D16 | S, V | M1 |
| RUN-008 | `auto_stop` は §8.5 の「アクティブと見なすもの」だけを基準に停止し、停止の 60 秒前に通知する | §8.5 | V | M3 |
| RUN-009 | 取り消された・失敗した長時間処理は、完成済みの成果物を残し、途中成果物を破棄する | §9.7 | A | M1 |

### 17.2 セキュリティ・認可

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| SEC-001 | bind 元は fd で検証し、適用まで固定する。検証後の symlink 差し替えは効かない | §6.4(1)(2)、D18 | S | M2 |
| SEC-002 | 禁止パス・ドット付きパス・root 所有パスの bind は拒否され、理由と例外手順が表示される | §5.3、§6.4(1)、§7.3 | S | M2 |
| SEC-003 | bind はすべて `nosuid,nodev` で適用される。ゲスト root が作った setuid-root ファイルはホストで無効 | §6.4(2)、D18 | S | M2 |
| SEC-004 | bind 先（dst）は §6.4(3) の規則で検証され、予約領域とマウントポイントの symlink は拒否される | §6.4(3) | S | M2 |
| SEC-005 | ストアの書き込み・展開・削除は `cap-std` 経由で行い、展開に総容量・エントリ数・展開比の上限がある | §6.4(4) | U, S | M1 |
| SEC-006 | `.desktop` は名前・アイコン・カテゴリ・MIME のみ抽出し、`Exec` は固定形式で出力される | §6.4(5) | U | M4 |
| SEC-007 | Git 認証は `get` のみ中継し、URL の許可判定は §6.4(6) の規則に従う | §6.4(6) | U, S | M5 |
| SEC-008 | UDS のピアは `SO_PEERCRED` と `SO_PEERPIDFD` で検証され、`isolated` はマップ範囲を照合する | §6.4(7) | S | M2 |
| SEC-009 | `/run/subspace/<uid>/<m>` は所有者以外が到達できず、別 UID からのソケット接続は拒否される | §6.4(8)、§4 | S | M2 |
| SEC-010 | 通知は許可マークアップ以外を除去し、偽装ヒントを破棄し、マシンごとにレート制限される | §6.4(9) | U, S | M4 |
| SEC-011 | URL・ファイル起動は許可スキーム・領域内の通常ファイルのみ受理し、実行につながるものと `mailto:` の `attach` を拒否する | §6.4(10) | U, S | M4 |
| SEC-012 | 所有者・権限が不適切なポリシーファイルがあると、daemon は起動を拒否する | §6.4(11) | S | M2 |
| SEC-013 | `.subspace` は信頼リスト（`trusted.toml`）に登録されたディレクトリでのみ有効 | §6.4(12)、§7.2 | S | M2 |
| SEC-014 | root の daemon は、ユーザー所有ディレクトリ内の既存エントリを開いて書かない。symlink 差し替えで任意ファイルへ書かされない | §6.4(13)、D23 | S | M1 |
| SEC-015 | ゲストから受け取る fd は型を検証し、ホストの TTY の fd をゲストへ渡さない。偽の `agent.sock` で端末を操作されない | §6.4(14)、§8.2、D24 | S | M1 |
| SEC-016 | `isolated` は idmapped mount が使えない環境で `chown` へ落ちず、失敗して理由を示す | D08、§6.1 | S, V | M2 |
| SEC-017 | `audio = "full"` の承認画面は、PipeWire 全体への接続であることを示す | §6.2、§10.2、D13 | C | M5 |
| POL-001 | 権限は §6.2 の Action ごとに認可され、ある Action の承認は他の Action の許可にならない | §6.2、§6.5 | S | M1 |
| POL-002 | 認可は呼び出し元と差分ハッシュに束縛され、daemon は承認された差分のみを、適用直前の再検証のうえ適用する | §6.2 | S | M1 |
| POL-003 | 認可手段がない非対話環境では終了コード 3 で失敗し、必要な Action と手順を表示する | §6.2 | C | M1 |
| POL-004 | `import` と `clone` で引き継がれる権限は新規付与と同じ扱いで認可され、アーカイブ内の権限と `[[grant]]` は自動的に有効にならない | §6.2、§9.5 | S, D | M3 |
| POL-005 | 監査ログは §6.3 の事象を構造化フィールド付きで記録し、コマンド引数・環境変数を含まない | §6.3 | S | M1 |

### 17.3 イメージ・ストレージ

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| IMG-001 | 署名検証に失敗したら停止する（警告のみで続行しない） | §9.1、D03 | S | M1 |
| IMG-002 | 署名ポリシーがないエイリアスは `pin` との一致で発行元を確認し、不一致は同意フローに入る | §9.1、D03 | S | M1 |
| IMG-003 | 発行元を確認できないイメージは、同意なしに受け入れず、digest が変わったら再度同意を求める | §9.1 | S | M1 |
| IMG-004 | provision は冪等で、同じ key のベースは再利用される | §9.1 | V | M1 |
| IMG-005 | `[images].registries` 外からの取得は拒否される | §3.4、§5.3 | S | M1 |
| IMG-006 | upstream と provision 結果は digest・導入パッケージ・信頼の方式を `image.json` に記録する | §9.1、§16.4 | V | M1 |
| STO-001 | `snapshot create` は `cgroup.freeze`（3 秒上限）の下で rootfs と home を同時刻に取得し、crash-consistent と記録する | §9.4 | D | M3 |
| STO-002 | `snapshot restore` は停止中のみ可能で、対象と維持される内容を示し、安全用 snapshot を作る | §9.4、§7.4 | D | M3 |
| STO-003 | `export --live` は一時 snapshot から出力し、失敗しても一時 snapshot と `.partial` を残さない | §9.5 | D, A | M3 |
| STO-004 | `export` と `import` の往復で ACL・拡張属性・capability の差分がゼロ | §9.5 | D | M3 |
| STO-005 | `integrated` の `import` は所有者 UID が異なる場合に既定で失敗し、`--remap-owner` でのみ変換する | §9.5 | D | M3 |
| STO-006 | `rm` の削除範囲（`--keep-home` を含む）は §7.4 のとおりで、bind 先のホストデータを削除しない | §7.4 | D | M3 |
| STO-007 | ストアの空きが閾値を下回ると `start` / `snapshot` / `pull` / `new` を拒否し、ENOSPC 後にストアが整合する | §9.3 | A | M2 |
| STO-008 | `.partial` / `.deleting` / `--ephemeral` の残骸はマシンとして現れず、起動・実行・`export` の対象にならず、`doctor` が回収する | §9.7 | A | M1 |
| STO-009 | `run --ephemeral` は rootfs のみ（`=all` で home も）破棄する | §9.4 | D | M3 |

### 17.4 CLI・診断

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| CLI-001 | `run` はゲストの終了コードをそのまま返し、Subspace 自身の失敗は 125、`--status-fd` で起源を判別できる | §7.6 | C | M1 |
| CLI-002 | 標準出力は結果、標準エラー出力は進捗と診断。`--json` は §16.8 の形式 | §7.5、§16.8 | C | M1 |
| CLI-003 | `--dry-run` は何も変更せず、対象・削除範囲・必要な認可を表示する | §7.2 | C | M3 |
| CLI-004 | `--help`・man・補完・ドキュメントのコマンド名・用語・終了コードが一致する | §7.7 | C | M1 |
| CLI-005 | エラーは §7.6 の形式で、コードは §16.7 に定義されたものだけを使う | §7.6、§16.7 | C | M1 |
| CLI-006 | マシン解決順は §7.2 に従い、明示引数以外は由来を表示する | §7.2 | C | M2 |
| CLI-007 | マシン名の形式・予約語の衝突は拒否される | §2 D22、§7.2 | U, C | M1 |
| CLI-008 | `new` の作成前概要は `info` と同じ項目を示し、プロファイルの違いを説明する | §6.1、§12.2 | C | M1 |
| DOC-001 | `doctor` は §12.1 の各カテゴリを検査し、原因と解決コマンドを示す。`--fix` は再生成・残骸 GC・GID 再同期のみ | §12.1、§7.2 | V | M1 |
| DOC-002 | `info` は §12.2 の項目と値の由来を表示し、未反映の変更を `pending-restart` で示す | §12.2、§5.5 | C | M1 |

### 17.5 ネットワーク・資源・デバイス

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| NET-001 | `pasta` のポート転送はホストのループバックのみで、外部への公開は `expose` したポートに限る | §11.4 | V | M1 |
| NET-002 | ゲストからホストの loopback への到達は既定で不可で、`host_access` したポートのみ到達できる | §11.4 | V, S | M2 |
| NET-003 | `network host` は明示 opt-in と認可を要し、起動時に警告を表示する | §11.4、§6.2 | C | M2 |
| RES-001 | すべての資源項目に既定値があり、起動時に算出した実効値が `info` に表示される | §5.2 | C | M2 |
| RES-002 | `shm_size` が実効 `memory_max` の 50% を超える設定はエラー | §5.2 | U | M2 |
| DEV-001 | `gpu`（render node）はプロファイルの既定に従って公開される | §6.1、§11.1 | V | M4 |
| DEV-002 | CDI の未対応の要素・フックはエラーにする（黙って無視しない） | §11.2 | U | M5 |
| DEV-003 | `input` / `uinput` / `usb` は専用の Action で認可される | §6.2、§11.1 | S | M5 |

### 17.6 デスクトップ

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| GUI-001 | security context で Wayland を公開し、コンポジタ再起動後は同一ソケットで再登録される | §10.1 | G | M4 |
| GUI-002 | ゲスト内 Xwayland と XWM により、X11 アプリのフォーカス・配置・クリップボードが動作する | §10.1 | G | M4 |
| GUI-003 | 音声は再生のみが既定で、録音は `audio = "full"` と認可を要する | §10.2 | G, S | M4 |
| GUI-004 | 通知・Settings・OpenURI は §10.2 の範囲で動作し、それ以外は `UnknownMethod` / `NotFound` を返す | §10.2 | G | M4 |
| GUI-005 | `launch` の失敗は §10.5 の区分で診断される | §10.5 | G | M4 |

### 17.7 性能

| ID | 要件 | 根拠 | テスト | M |
| --- | --- | --- | --- | --- |
| PERF-001 | Warm `run <m> -- true` は p50 5 ms / p95 15 ms（基準環境） | §13.1 | P | M1 |
| PERF-002 | コールド起動から最初のコマンドまで 4 秒以内（ベース取得済み・停止中のマシン） | §13.1 | P | M1 |


---

# AGENTS.md — Subspace 実装者向けの規約

この文書は、Subspace を実装・変更する人と AI のための規約である。仕様は `00-index.md` から読む。ここには仕様に書かない「作業の進め方」と「守る形」を置く。

## 1. 仕様との関係

- 仕様が正本。実装と仕様が食い違ったら、実装で黙って吸収せず、仕様の誤りか実装の誤りかを判断して、どちらかを直す。
- 同じ事実が複数の章にあるときは、`00-index.md` の「正本」の表の章に従う。
- 〔M0〕〔仮〕〔公開時〕の項目は確定していない。勝手に決めて固定せず、定数か feature flag に分離し、確定後の差し替えが 1 か所で済むようにする。
- 実装の変更は要件 ID（§17）に紐づける。コミットメッセージとテスト名に ID を含める（例: `SEC-003`）。要件に ID がない変更は、先に仕様へ要件を追加する。

## 2. クレートの依存規則

| クレート | 規則 |
| --- | --- |
| `subspace-cli` | `subspace-proto` と `subspace-config` のみに依存する。`tokio`・`zbus` を含めない。非同期ランタイムなしで動く |
| `subspace-agent` | musl 静的リンク。`tokio` に依存しない。C 依存を持たない |
| `subspace-daemon` | `tokio` と `zbus` を使う。ストア・OCI・provision は `subspace-store` を通す |
| `subspace-bridge` | マウント操作をしない。`tokio` と `zbus` と `wayland-client` を使う |
| `subspace-store` | daemon のみが依存する |
| `subspace-proto` / `subspace-config` | 型の正本。JSON Schema はこの型から生成する |

## 3. コードの規約

- Rust Edition 2024。`cargo fmt`、`cargo clippy -- -D warnings`、`cargo deny`、`cargo vet` を CI で通す。`Cargo.lock` は固定する。
- 設定・IPC の型は `serde` + `deny_unknown_fields`。未知のキーを黙って捨てない。
- `unsafe` は `rustix` などの安全な API で表現できない箇所だけに限り、モジュールを分けて不変条件をコメントに書く。
- 信頼できないパスを `std::fs` で直接開かない。ストアは `cap-std` の `Dir`、ホスト上のユーザー指定パスは `openat2(RESOLVE_BENEATH | RESOLVE_NO_SYMLINKS)`、ゲスト rootfs の解決は `RESOLVE_IN_ROOT` を使う（§6.4）。
- root の daemon が、ユーザー所有のディレクトリ内の既存エントリを開いて書かない（§6.4(13)）。
- シェル文字列を組み立てて実行しない。外部コマンドは引数配列で呼ぶ。
- ログは `tracing`。コマンドの引数・環境変数・資格情報をログに出さない（§6.3）。

## 4. 守る振る舞い

- **暗黙のフォールバック禁止。** 要件を満たせなければ、理由と解決手順を示して失敗する。緩和は利用者の明示同意と `machine.toml` への記録を伴う（原則 4）。特に、`isolated` で `chown` へ切り替える、`PrivateUsers=no` にする、署名検証の失敗を警告にとどめる、を実装しない。
- **権限の追加は Polkit の Action 単位で認可する**（§6.2、§6.5）。ある Action の承認を他の権限に流用しない。daemon に認可なしで状態を変える経路を作らない。
- **起動時に rootfs へ書かない**（原則 9、§8.7）。
- **ゲストが供給するものは非信頼**（§3.3）。fd は型を検証し、ホストの TTY の fd を渡さず、ゲスト内のデータをホスト側で実行・解釈する前に検証する。
- **通信は §3.4 の区分 A のみ。** 更新確認・テレメトリ・クラッシュ報告・アカウントを入れない。
- 破壊的な操作は、実行前に対象・影響を表示し、`--dry-run` を持つ（§7.4）。
- 長時間処理は `.partial` で作り、完成した時点で `rename` する。中断・失敗で残骸を残さない（§9.7）。

## 5. エラーと出力

- エラーは `E_*` コード（§16.7）と §7.6 の形式で返す。新しいコードは §16.7 に追加してから使う。
- 標準出力は結果、標準エラー出力は進捗と診断。`--json` は §16.8 の形式。
- 利用者に見える文言は翻訳可能な文字列として管理し、用語は `00-index.md` の用語集に合わせる。`--help`・man・補完・docs・実装で同じ語を使う。

## 6. テスト

- 要件ごとに、§17 に書かれた種別のテストを置く。セキュリティ要件は、拒否されることを確認する負のテストを必ず含める。
- 中断・異常系: 長時間処理の任意の段階で `Ctrl+C` と SIGKILL を与え、回収と再試行を確認する（RUN-009）。
- 性能は基準環境（§13.1）で測り、環境と生データを残す。性能のために整合性・安全性を弱める変更は受け入れない。

## 7. 進め方

1. マイルストーンの順に進める（M0 → M1 → …）。各マイルストーンの完了条件と復旧条件（§14）を満たすことを終わりとする。
2. M0 の検証項目は、結果を `compat.toml` と §15 の審議事項へ反映してから、依存する実装に着手する。
3. 仕様に曖昧さを見つけたら、実装を始める前に仕様を明確にする（用語・数値・パス・権限）。曖昧なまま実装して後で合わせない。


---

