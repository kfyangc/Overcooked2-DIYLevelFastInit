# 1.10.0-beta.1

## English

**Pre-release.**

Adds in-place 128 KiB LZ4HC conversion for shared dependency packs (`common0*` and `commonW*`), significantly reducing their load time and resident memory, and simplifies pre-entry shared-bundle gating.

- **In-place 128 KiB LZ4HC conversion for shared packs**: Adds `Loading.OptimizeSharedCommonBundlesOnStartup` (default `true`, restart required). On startup, checks DIYLevel `common0*` (excluding synchronous `common`) and taken-over WLoader `commonW*` packs and replaces LZMA-compressed files in place with verified, content-equivalent 128 KiB independent-block LZ4HC bundles (no backup retained; verified fast-bundle stamps are stored in `catalog.index` so subsequent launches skip probes and dispatch on frame 0). Conversion runs smallest-first in a single memory-budgeted batch, streaming each verified bundle straight into `AssetBundle.LoadFromFileAsync`, deferring Pass-1 level-set conversion and manual/auto refresh until done, and showing live `DIY common` progress in the corner label.
- **Simplified pre-entry shared-bundle gate**: Because LZ4HC shared packs settle quickly with low resident memory, level entry no longer scans a per-level `common*` dependency graph and instead awaits all shared packs (short-circuiting when ready, boosting in-flight requests to top priority otherwise; timeout extends from the default 60 s to 300 s while converting, keeping the 20 s stall guard and `EnsureResolvedReferences` safety net).
- **Lifecycle & edge-case guards**: Invalidates cover preview cache entries on shared-bundle replacement, tracks externally loaded shared bundles to avoid duplicate loads, and cancels in-flight shared conversion batches cleanly on plugin shutdown.

## Deutsch

Vorabversion. Gemeinsame Abhängigkeitspakete (`common0*`, `commonW*`) benötigen weniger Arbeitsspeicher und laden schneller.
- Mit `Loading.OptimizeSharedCommonBundlesOnStartup` (standardmäßig `true`, Neustart erforderlich) werden LZMA-Pakete beim Start durch geprüfte, inhaltsgleiche LZ4HC-Pakete mit unabhängigen 128-KiB-Blöcken ersetzt; `common` bleibt unverändert. **Keine Originalkopie bleibt erhalten.** `catalog.index` speichert Prüfdaten, sodass unveränderte Pakete beim nächsten Start sofort geladen werden. Kleinere Dateien zuerst; währenddessen warten weitere Set-Konvertierungen und Aktualisierungen. Die Anzeige `DIY common` zeigt den Fortschritt.
- Beim Betreten einer Ebene wird auf alle gemeinsamen Pakete gewartet (kein Warten, wenn bereit; laufende Ladevorgänge erhalten höchste Priorität). Während der Konvertierung steigt das Zeitlimit von 60 auf 300 Sekunden; die 20-Sekunden-Stillstandserkennung und Referenzprüfung bleiben erhalten.
- Ersetzte Pakete invalidieren Vorschaubilder; bereits extern geladene Pakete werden nicht erneut geladen; beim Entladen wird die Konvertierung sicher abgebrochen.

## Français

Version préliminaire. Réduit sensiblement le temps de chargement et la mémoire des packs de dépendances partagées (`common0*`, `commonW*`).
- `Loading.OptimizeSharedCommonBundlesOnStartup` (`true` par défaut, redémarrage requis) remplace au démarrage les packs LZMA par des packs LZ4HC vérifiés, de contenu identique, à blocs indépendants de 128 Kio, sauf `common`. **Aucune sauvegarde d'origine n'est conservée.** `catalog.index` mémorise la vérification pour charger immédiatement les fichiers inchangés au prochain démarrage. Les petits fichiers passent en premier, les autres conversions et actualisations attendent. `DIY common` affiche la progression.
- L'entrée attend tous les packs partagés (aucune attente s'ils sont prêts, priorité maximale aux chargements en cours). Pendant la conversion, le délai passe de 60 à 300 s ; la détection de blocage après 20 s et la vérification des références restent actives.
- Invalide le cache des aperçus lors d'un remplacement, évite les doublons de chargement externe et annule proprement la conversion au déchargement.

## Italiano

Versione preliminare. Riduce sensibilmente memoria e tempi di caricamento dei pacchetti condivisi (`common0*`, `commonW*`).
- `Loading.OptimizeSharedCommonBundlesOnStartup` (`true` predefinito, riavvio necessario) sostituisce all'avvio i pacchetti LZMA con equivalenti LZ4HC verificati a blocchi indipendenti da 128 KiB, escluso `common`. **Non conserva copie originali.** `catalog.index` registra le verifiche per caricare subito i file invariati al prossimo avvio. Prima i file più piccoli; altre conversioni e aggiornamenti attendono. `DIY common` mostra l'avanzamento.
- L'ingresso attende tutti i pacchetti condivisi (nessuna attesa se pronti, massima priorità ai caricamenti in corso). Durante la conversione il timeout passa da 60 a 300 s; restano il controllo di stallo di 20 s e la verifica dei riferimenti.
- Invalida le anteprime alla sostituzione, evita di ricaricare pacchetti già caricati esternamente e annulla la conversione in sicurezza allo scaricamento.

## 한국어

사전 출시 테스트 버전입니다. 공유 의존성 번들(`common0*`, `commonW*`)의 메모리 사용량과 로딩 시간을 크게 줄입니다.
- `Loading.OptimizeSharedCommonBundlesOnStartup`(기본값 `true`, 재시작 필요)으로 시작 시 LZMA 번들을 검증된 동일 콘텐츠의 128 KiB 독립 블록 LZ4HC 번들로 교체합니다. `common`은 제외됩니다. **원본 백업은 남기지 않습니다.** `catalog.index`에 검증 정보를 저장해 다음 실행에서 변경 없는 번들을 즉시 로드합니다. 작은 파일부터 변환하며 다른 변환과 새로고침은 대기합니다. `DIY common`에 진행률이 표시됩니다.
- 레벨 입장 시 모든 공유 번들이 준비되기를 기다립니다(준비된 경우 대기 없음, 진행 중인 로딩은 최고 우선순위). 변환 중 제한 시간은 60초에서 300초로 늘어나며 20초 정체 감지와 참조 검증은 유지됩니다.
- 번들 교체 시 미리보기 캐시 무효화, 외부에서 로드된 번들의 중복 로드 방지, 플러그인 종료 시 변환 안전 취소를 지원합니다.

## Español (España)

Versión preliminar. Reduce considerablemente la memoria y el tiempo de carga de los paquetes compartidos (`common0*`, `commonW*`).
- `Loading.OptimizeSharedCommonBundlesOnStartup` (`true` por defecto, requiere reinicio) sustituye al iniciar los paquetes LZMA por equivalentes LZ4HC verificados con bloques independientes de 128 KiB, salvo `common`. **No se conservan copias originales.** `catalog.index` registra la verificación para cargar inmediatamente los archivos sin cambios en el siguiente inicio. Primero se convierten los más pequeños; las demás conversiones y actualizaciones esperan. `DIY common` muestra el progreso.
- Al entrar en un nivel se espera a todos los paquetes compartidos (sin espera si están listos, máxima prioridad para las cargas pendientes). Durante la conversión, el límite sube de 60 a 300 s; se mantienen la detección de bloqueo de 20 s y la validación de referencias.
- Invalida las vistas previas al sustituir paquetes, evita duplicar cargas externas y cancela la conversión de forma segura al descargar el complemento.

## 简体中文

**预发布测试版。**

新增共享依赖包（`common0*` / `commonW*`）原地 LZ4HC 转换，大幅降低共享依赖包的内存占用与加载耗时，并简化进图前共享依赖等待逻辑。

- **共享依赖包原地转换为 128 KiB LZ4HC**：新增配置 `Loading.OptimizeSharedCommonBundlesOnStartup`（默认 `true`，重启生效）。启动时检查 DIYLevel `common0*`（不含同步加载的 `common`）及接管的 WLoader `commonW*` 共享包，将 LZMA 压缩文件经校验后原地替换为等价的 128 KiB 独立块 LZ4HC 包（不保留旧备份；已校验的快速包指纹记录在 `catalog.index`，后续启动免探测并直接在第 0 帧发起加载）。转换按文件由小到大在单个受内存预算约束的批次中执行，每完成一个即流式加载，转换期间延后 Pass-1 关卡集转换及手动/自动热刷新，并在右上角角标显示 `DIY common` 与实时转换进度。
- **简化进图前共享包门禁**：LZ4HC 共享包加载快且内存驻留低，进图前不再构建逐关 `common*` 依赖图，改为直接等待全部共享包就绪（全部就绪时零等待，未就绪时将进行中请求提升至最高优先级；转换期间等待超时自动从默认 60 秒放宽至 300 秒，并保留 20 秒无进展停滞检测与进图引用兜底校验）。
- **边界与生命周期加固**：共享包发生替换时自动失效封面预览缓存；正确追踪外部已加载的共享包避免重复加载；插件卸载时安全取消进行中的共享包转换。

## 繁體中文

預發布測試版。新增共享相依套件（`common0*`／`commonW*`）原地 LZ4HC 轉換，大幅降低記憶體用量與載入時間。
- 新增 `Loading.OptimizeSharedCommonBundlesOnStartup`（預設 `true`，重新啟動生效）。啟動時將 DIYLevel 與接管的 WLoader LZMA 共享套件（不含同步載入的 `common`）原地替換為經驗證、內容等價的 128 KiB 獨立區塊 LZ4HC 套件。**不保留原件備份。** 在 `catalog.index` 記錄驗證指紋，下次啟動免探測並於第 0 幀載入。依檔案由小到大在記憶體預算內轉換並逐一載入，期間延後 Pass-1 關卡集轉換及手動／自動熱重新整理。`DIY common` 顯示即時進度。
- 進入關卡前直接等待所有共享套件，不再逐關掃描相依圖（已就緒則零等待，進行中的請求提升至最高優先順序）。轉換期間逾時從 60 秒延長至 300 秒，保留 20 秒停滯偵測與參照驗證。
- 替換共享套件時使封面快取失效，追蹤外部已載入套件以避免重複載入，外掛卸載時安全取消轉換。

## Русский

Предварительная версия. Снижает расход памяти и время загрузки общих пакетов зависимостей (`common0*`, `commonW*`).
- `Loading.OptimizeSharedCommonBundlesOnStartup` (по умолчанию `true`, требуется перезапуск) заменяет при запуске LZMA-пакеты проверенными эквивалентными LZ4HC-пакетами с независимыми блоками 128 КиБ, кроме `common`. **Оригиналы не сохраняются.** В `catalog.index` записываются результаты проверки для немедленной загрузки неизменённых пакетов при следующем запуске. Сначала обрабатываются меньшие файлы; остальные преобразования и обновления ждут. `DIY common` показывает ход работы.
- Перед входом ожидается готовность всех общих пакетов (без ожидания, если готовы; текущие загрузки получают высший приоритет). При преобразовании тайм-аут увеличен с 60 до 300 с; проверка отсутствия прогресса за 20 с и проверка ссылок сохранены.
- При замене сбрасывается кэш обложек, исключается повторная загрузка внешних пакетов, при выгрузке плагина преобразование безопасно отменяется.

## 日本語

プレリリース版です。共有依存バンドル（`common0*`、`commonW*`）のメモリ使用量と読み込み時間を大幅に削減します。
- `Loading.OptimizeSharedCommonBundlesOnStartup`（既定値 `true`、再起動が必要）により、起動時に `common` を除く LZMA バンドルを、検証済みで内容が等価な 128 KiB 独立ブロックの LZ4HC バンドルに置換します。**元ファイルのバックアップは保持されません。** `catalog.index` に検証情報を記録し、次回は変更のないバンドルを即時に読み込みます。小さいファイルから変換し、ほかの変換と更新は待機します。`DIY common` で進捗を表示します。
- ステージ開始時は全共有バンドルの準備を待ちます（準備済みなら待機なし、読み込み中は最高優先度）。変換中はタイムアウトが 60 秒から 300 秒に延長され、20 秒の停滞検出と参照検証は維持されます。
- バンドル置換時のプレビューキャッシュ無効化、外部で読み込まれたバンドルの重複読み込み防止、プラグイン終了時の安全な変換中止に対応します。

## Polski

Wersja przedpremierowa. Znacznie skraca ładowanie i zmniejsza zużycie pamięci przez wspólne pakiety zależności (`common0*`, `commonW*`).
- `Loading.OptimizeSharedCommonBundlesOnStartup` (domyślnie `true`, wymagany restart) zastępuje przy starcie pakiety LZMA zweryfikowanymi odpowiednikami LZ4HC o niezależnych blokach 128 KiB, poza `common`. **Kopie oryginałów nie są zachowywane.** `catalog.index` zapisuje wyniki weryfikacji, by przy kolejnym starcie od razu ładować niezmienione pliki. Najpierw mniejsze pliki; inne konwersje i odświeżanie czekają. `DIY common` pokazuje postęp.
- Wejście na poziom czeka na wszystkie wspólne pakiety (bez oczekiwania, gdy są gotowe; trwające ładowanie ma najwyższy priorytet). Podczas konwersji limit rośnie z 60 do 300 s; pozostaje wykrywanie zastoju po 20 s i sprawdzanie odwołań.
- Wymiana pakietu unieważnia pamięć podręczną okładek, zapobiega ponownemu ładowaniu pakietów zewnętrznych i bezpiecznie przerywa konwersję przy wyłączaniu wtyczki.

## Português (Brasil)

Versão de pré-lançamento. Reduz bastante o tempo de carregamento e o uso de memória dos pacotes compartilhados (`common0*`, `commonW*`).
- `Loading.OptimizeSharedCommonBundlesOnStartup` (padrão `true`, requer reinício) substitui na inicialização pacotes LZMA por equivalentes LZ4HC verificados, com blocos independentes de 128 KiB, exceto `common`. **Não mantém cópias dos originais.** `catalog.index` registra a verificação para carregar imediatamente arquivos inalterados na próxima inicialização. Os menores são convertidos primeiro; outras conversões e atualizações aguardam. `DIY common` exibe o progresso.
- A entrada na fase aguarda todos os pacotes compartilhados (sem espera se estiverem prontos; prioridade máxima às cargas em andamento). Durante a conversão, o limite passa de 60 para 300 s; a detecção de travamento de 20 s e a validação de referências continuam.
- Invalida o cache de capas ao substituir pacotes, evita duplicar cargas externas e cancela a conversão com segurança ao descarregar o plugin.

# 1.9.12

## English

Significantly speeds up startup cataloging, level cover preview loading, and bundle LZ4HC conversion I/O.

- **Unified catalog index & background startup scan**: Consolidates per-set `<sha256>.catalog` files into a single versioned binary index `catalog.index` (automatically migrating legacy caches) that also stores verified fast-bundle (LZ4HC / raw / LZ4) and non-bundle file stamps so unchanged files skip UnityFS header probes on subsequent launches. Index loading, directory enumeration, Pass-0/Pass-1 classification, and cached metadata preloading now run on a managed background worker; Pass-0 sets bypass empty conversion batches entirely, publish in directory order with batched menu refreshes, use a bounded 4-worker managed metadata prefetch pool for cold misses, and flush the unified index once on completion.
- **Direct UnityFS cover reader & memory-only preview LRU**: Adds a pure-managed `DirectCoverReader` that reads cover textures directly from independent LZ4/raw `info*` bundles on demand in the background (downscaling uncompressed `RGB24`/`RGBA32`/`ARGB32`/`BGRA32` off the main thread to at most 640×360, and uploading `DXT1`/`DXT5` payloads via `LoadRawTextureData`), bypassing native `AssetBundle` opens, full `LevelInfoSO` graphs, `ReadPixels`, `EncodeToPNG`, and `Resources.UnloadUnusedAssets()`. Unsupported bundles or cross-bundle external sprites/textures fall back seamlessly to the native async preview path. Removes the persistent `.thumb` disk cache and startup thumbnail prewarming in favor of a memory-only byte-budget LRU (24 MiB / 64 entries cap, fingerprinted per level set and cleared on level entry/shutdown), while preserving next-frame sprite application and draining active reads before hot refresh mutates `info*` files.
- **Fewer redundant SHA-256 passes & header probes during conversion**: Collapses repeated bundle header probes in `InfoBundleOptimizer` into a single open (`UnityFsRepacker.Classify`), merges output hashing with block-decode verification into one pass, and eliminates redundant full-file re-hashes around atomic replacement and backup cleanup.

## Deutsch

- **Katalog und Start:** Ein versionierter Index `catalog.index` ersetzt die einzelnen `<sha256>.catalog`-Dateien und migriert alte Caches. Unveränderte schnelle Pakete (LZ4HC/raw/LZ4) und Nicht-Paketdateien werden erkannt, ohne den UnityFS-Header erneut zu prüfen. Index, Verzeichnisprüfung und Klassifizierung laufen im Hintergrund; bis zu vier Worker lesen fehlende Metadaten vorab. Fertige Sets erscheinen in Verzeichnisreihenfolge, Menüaktualisierungen werden gebündelt.
- **Vorschaubilder:** `DirectCoverReader` liest unterstützte LZ4/raw-`info*`-Pakete direkt im Hintergrund (max. 640×360 für unkomprimierte Texturen, DXT1/DXT5 direkt). Andere Formate oder externe Texturen nutzen die bisherige asynchrone Vorschau. Der Festplatten-Cache `.thumb` und das Vorladen beim Start entfallen; der RAM-LRU-Cache umfasst 24 MiB/64 Bilder, wird pro Set geprüft und beim Levelstart/Beenden geleert. Vor einer Aktualisierung werden Lesevorgänge abgeschlossen.
- **Konvertierung:** Eine Header-Prüfung und ein gemeinsamer SHA-256-/Blockprüfdurchlauf statt mehrfacher Dateizugriffe beschleunigen LZ4HC-Konvertierungen.

## Français

- **Catalogue et démarrage :** L'index versionné `catalog.index` remplace les fichiers `<sha256>.catalog` et migre les anciens caches. Les packs rapides (LZ4HC/raw/LZ4) et fichiers non-pack inchangés évitent les nouvelles lectures d'en-têtes UnityFS. Indexation, analyse des dossiers et classement en arrière-plan ; jusqu'à quatre workers préchargent les métadonnées manquantes. Publication dans l'ordre des dossiers, actualisations du menu groupées.
- **Aperçus :** `DirectCoverReader` lit directement les packs `info*` LZ4/raw compatibles en arrière-plan (textures non compressées limitées à 640×360, DXT1/DXT5 chargés directement). Formats non pris en charge ou textures externes : retour à l'aperçu asynchrone d'origine. Plus de cache disque `.thumb` ni de préchauffage au démarrage ; cache LRU en RAM de 24 Mio/64 images, validé par ensemble et vidé à l'entrée en niveau/à la fermeture. Les lectures se terminent avant l'actualisation.
- **Conversion :** Une seule lecture d'en-tête et une vérification combinée SHA-256/blocs évitent les lectures redondantes et accélèrent LZ4HC.

## Italiano

- **Catalogo e avvio:** L'indice versionato `catalog.index` sostituisce i singoli `<sha256>.catalog` e migra le cache precedenti. Pacchetti veloci (LZ4HC/raw/LZ4) e file non-pacchetto invariati evitano nuove letture dell'intestazione UnityFS. Indice, scansione e classificazione in background; fino a 4 worker precaricano metadati mancanti. Pubblicazione in ordine di cartella con aggiornamenti del menu raggruppati.
- **Anteprime:** `DirectCoverReader` legge direttamente in background i pacchetti `info*` LZ4/raw supportati (texture non compresse fino a 640×360, DXT1/DXT5 caricati direttamente). Formati non supportati o texture esterne usano l'anteprima asincrona originale. Eliminati cache su disco `.thumb` e preriscaldamento all'avvio; cache LRU RAM da 24 MiB/64 immagini, verificata per gruppo e svuotata all'ingresso o all'uscita. Le letture terminano prima dell'aggiornamento.
- **Conversione:** Una sola lettura dell'intestazione e verifica combinata SHA-256/blocchi riducono l'I/O e velocizzano LZ4HC.

## 한국어

- **카탈로그 및 시작:** 개별 `<sha256>.catalog`를 버전 관리되는 `catalog.index`로 통합하고 기존 캐시를 자동 이전합니다. 변경 없는 빠른 번들(LZ4HC/raw/LZ4) 및 비번들 파일은 UnityFS 헤더 확인을 생략합니다. 인덱스 읽기, 디렉터리 검색, 분류를 백그라운드로 옮기고 최대 4개 작업자가 누락 메타데이터를 미리 읽습니다. 디렉터리 순서대로 세트를 표시하고 메뉴 갱신을 일괄 처리합니다.
- **미리보기:** `DirectCoverReader`가 지원되는 LZ4/raw `info*` 번들을 백그라운드에서 직접 읽습니다(비압축 텍스처 최대 640×360, DXT1/DXT5 직접 업로드). 지원하지 않는 형식이나 외부 텍스처는 기존 비동기 방식으로 처리합니다. 디스크 `.thumb` 캐시와 시작 시 사전 로딩을 제거하고 24 MiB/64장 메모리 LRU 캐시로 전환합니다. 세트별 검증, 레벨 입장/종료 시 비우기, 새로고침 전 읽기 완료를 지원합니다.
- **변환:** 헤더 확인을 한 번으로 줄이고 SHA-256과 블록 검증을 한 번에 수행해 LZ4HC 변환 속도를 높입니다.

## Español (España)

- **Catálogo e inicio:** El índice versionado `catalog.index` sustituye los archivos `<sha256>.catalog` y migra las cachés anteriores. Los paquetes rápidos (LZ4HC/raw/LZ4) y otros archivos sin cambios evitan nuevas comprobaciones de cabecera UnityFS. Lectura del índice, escaneo y clasificación en segundo plano; hasta cuatro trabajadores precargan metadatos ausentes. Publicación por orden de directorio y actualizaciones de menú agrupadas.
- **Vistas previas:** `DirectCoverReader` lee directamente en segundo plano los paquetes `info*` LZ4/raw compatibles (texturas sin comprimir hasta 640×360, DXT1/DXT5 con carga directa). Formatos no compatibles o texturas externas recurren a la vista previa asíncrona original. Se eliminan la caché de disco `.thumb` y la precarga al iniciar; caché LRU en RAM de 24 MiB/64 imágenes, validada por conjunto y vaciada al entrar/salir. Las lecturas finalizan antes de actualizar.
- **Conversión:** Una sola lectura de cabecera y una pasada combinada SHA-256/verificación de bloques agilizan LZ4HC.

## 简体中文

全面优化启动编目速度、关卡封面图预览性能以及资源包 LZ4HC 转换阶段的磁盘与哈希开销。

- **单文件目录索引与后台启动扫描**：将原先按关卡集分散保存的 `<sha256>.catalog` 合并为单个版本化二进制索引 `catalog.index`（自动兼容并迁移旧缓存），同时记录已校验的快速包（LZ4HC / raw / LZ4）与非包文件指纹，未变更文件下次启动直接跳过 UnityFS 包头探测。启动时的索引读取、目录枚举、分组判定与缓存预加载全部移至纯托管后台线程；无需转换的关卡集完全跳过空转换批次，主线程按目录序分片批量发布并合并菜单刷新，冷启动多集未命中时启用最多 4 线程的受控元数据预取池，并在启动/热刷新结束时一次性落盘索引。
- **封面图 UnityFS 直读与纯内存 LRU 预览缓存**：新增纯托管 `DirectCoverReader`，对独立块 LZ4/raw 格式的 `info*` 包直接按需在后台解析封面纹理（未压缩 `RGB24`/`RGBA32`/`ARGB32`/`BGRA32` 在后台线程缩放到不超过 640×360，`DXT1`/`DXT5` 直接经 `LoadRawTextureData` 上载），绕过原生 `AssetBundle` 加载、`LevelInfoSO` 完整对象图、`ReadPixels`、`EncodeToPNG` 与 `Resources.UnloadUnusedAssets()`；不支持的包格式或跨包外链纹理自动回退原生异步预览。移除磁盘 `.thumb` 缓存与启动后台缩略图预热，改为纯内存字节预算 LRU（24 MiB / 64 张上限，按单关卡集独立指纹校验，进图/退出时清空），并保持异步次帧写入与热刷新期间的直读排空等待。
- **减少转换期冗余哈希与包头探测**：合并 `InfoBundleOptimizer` 的多次包头探测为单次打开分类（`Classify`），并将转换校验中的输出文件 SHA-256 与逐块解码校验合并为单遍扫描，移除提交前后对源/输出文件的重复全量哈希读取，提升首次与增量 LZ4HC 转换效率。

## 繁體中文

全面加快啟動編目、關卡封面預覽及 LZ4HC 轉換。
- **單一目錄索引與背景掃描：** 將各關卡集 `<sha256>.catalog` 合併為版本化二進位索引 `catalog.index`，自動移轉舊快取，記錄已驗證快速套件（LZ4HC/raw/LZ4）和非套件檔案指紋，未變更檔案免重新探測 UnityFS 標頭。索引讀取、目錄列舉、分組判定與快取預載均移至背景執行緒；無須轉換的集合略過空批次，依目錄順序分批發布並合併選單重新整理，冷啟動未命中時最多 4 個工作執行緒預先讀取中繼資料，啟動／熱重新整理完成後一次寫入索引。
- **UnityFS 封面直讀與記憶體 LRU：** `DirectCoverReader` 從獨立區塊 LZ4/raw `info*` 套件於背景按需解析封面（非壓縮 RGB24/RGBA32/ARGB32/BGRA32 縮放至 640×360 以內，DXT1/DXT5 直接上傳），避開原生 AssetBundle 載入、完整 LevelInfoSO 物件圖與 PNG 編碼。不支援格式或跨套件外部紋理回退原生非同步預覽。移除磁碟 `.thumb` 快取與啟動縮圖預熱，改為記憶體 LRU（24 MiB／64 張，依關卡集個別驗證，進關／離開時清空）；保留次幀套用與熱重新整理前等待讀取完成。
- **轉換效能：** 套件標頭探測合併為單次分類，SHA-256 與逐區塊解碼驗證合為一次掃描，避免重複讀取整個檔案。

## Русский

- **Каталог и запуск:** Версионный индекс `catalog.index` заменяет отдельные `<sha256>.catalog` с миграцией старого кэша. Неизменённые быстрые пакеты (LZ4HC/raw/LZ4) и прочие файлы больше не требуют проверки заголовка UnityFS. Индекс, сканирование и классификация работают в фоне; до 4 потоков заранее читают отсутствующие метаданные. Наборы публикуются в порядке папок, обновления меню объединяются.
- **Обложки:** `DirectCoverReader` напрямую читает совместимые LZ4/raw-пакеты `info*` в фоне (несжатые текстуры до 640×360, DXT1/DXT5 загружаются напрямую). Неподдерживаемые форматы и внешние текстуры используют прежний асинхронный просмотр. Убраны дисковый кэш `.thumb` и предварительная загрузка при старте; LRU-кэш в памяти 24 МиБ/64 изображения проверяется по набору и очищается при входе/выходе. Чтение завершается перед обновлением.
- **Преобразование:** Одна проверка заголовка и общий проход SHA-256/проверки блоков сокращают повторный ввод-вывод и ускоряют LZ4HC.

## 日本語

- **カタログと起動：** セット別の `<sha256>.catalog` をバージョン付き `catalog.index` に統合し、旧キャッシュを移行します。変更のない高速バンドル（LZ4HC/raw/LZ4）や非バンドルファイルの UnityFS ヘッダー確認を省略。インデックス読み込み、フォルダー検索、分類をバックグラウンド化し、未キャッシュのメタデータを最大4ワーカーで先読みします。フォルダー順に公開し、メニュー更新をまとめます。
- **プレビュー：** `DirectCoverReader` が対応する LZ4/raw の `info*` をバックグラウンドで直接読み込みます（非圧縮テクスチャは最大640×360、DXT1/DXT5は直接転送）。非対応形式や外部テクスチャは従来の非同期処理に戻ります。ディスクの `.thumb` キャッシュと起動時の先読みを廃止し、24 MiB/64枚のメモリ LRU に変更。セット別に検証し、ステージ開始・終了時にクリア、更新前に読み取り完了を待ちます。
- **変換：** ヘッダー確認を1回にし、SHA-256 とブロック検証を同時に行い、重複読み込みを減らして LZ4HC 変換を高速化します。

## Polski

- **Katalog i start:** Wersjonowany indeks `catalog.index` zastępuje pliki `<sha256>.catalog` i migruje starszą pamięć podręczną. Niezmienione szybkie pakiety (LZ4HC/raw/LZ4) i pozostałe pliki nie wymagają ponownego sprawdzania nagłówka UnityFS. Indeks, skanowanie i klasyfikacja działają w tle; do 4 wątków wczytuje brakujące metadane. Publikacja w kolejności katalogów, grupowe odświeżanie menu.
- **Podgląd:** `DirectCoverReader` czyta obsługiwane pakiety `info*` LZ4/raw bezpośrednio w tle (nieskompresowane tekstury do 640×360, DXT1/DXT5 ładowane bezpośrednio). Nieobsługiwane formaty lub zewnętrzne tekstury korzystają z dotychczasowego asynchronicznego podglądu. Usunięto dyskowy cache `.thumb` i wstępne ładowanie przy starcie; RAM LRU 24 MiB/64 obrazy, weryfikowany per zestaw, czyszczony przy wejściu/wyjściu. Odczyty kończą się przed odświeżeniem.
- **Konwersja:** Jedna kontrola nagłówka i wspólny przebieg SHA-256/weryfikacji bloków ograniczają odczyty i przyspieszają LZ4HC.

## Português (Brasil)

- **Catálogo e inicialização:** O índice versionado `catalog.index` substitui os arquivos `<sha256>.catalog` e migra caches antigos. Pacotes rápidos (LZ4HC/raw/LZ4) e outros arquivos inalterados dispensam novas verificações do cabeçalho UnityFS. Leitura do índice, varredura e classificação em segundo plano; até quatro workers antecipam metadados ausentes. Publicação na ordem das pastas e atualização agrupada do menu.
- **Prévia de capas:** `DirectCoverReader` lê diretamente em segundo plano os pacotes `info*` LZ4/raw compatíveis (texturas sem compressão até 640×360, DXT1/DXT5 carregados diretamente). Formatos incompatíveis ou texturas externas usam a prévia assíncrona anterior. Sai o cache em disco `.thumb` e o pré-carregamento inicial; cache LRU em RAM de 24 MiB/64 imagens, validado por conjunto e limpo ao entrar/sair. Leituras terminam antes da atualização.
- **Conversão:** Uma única análise de cabeçalho e uma etapa combinada de SHA-256/verificação de blocos reduzem leituras redundantes e aceleram LZ4HC.

# 1.9.11

## English

Unifies `common0*` and `commonW*` shared dependency bundles onto the same equal-priority parallel background loader with full transitive dependency gating before level entry, and fixes false duplicate warnings when `OC2DIYLevelRuntimeWLoader` is co-located inside `OC2DIYLevel`.

- **Equal-priority parallel loading for `common0*` and `commonW*`**: Startup synchronously loads only `common` (cover and templates). All remaining DIYLevel `common*` packs (`common01..04`, `common01_textures`) and taken-over WLoader `commonW*` packs are dispatched concurrently in the same frame at equal priority without blocking catalog publication, and each request settles as soon as it finishes.
- **Pre-entry transitive dependency gating**: Before opening `info_*` or loading `LevelInfoSO` (covering host/single-player, gated client, and synchronous fallback entry paths), entry computes the full transitive closure of shared bundles referenced by the level's `info_*`, cross-set `info_*` dependencies, scene bundle, and shared-bundle-to-shared-bundle edges (e.g. `common02/03/04 -> common01 -> common01_textures`, `commonW3/W5/W6 -> commonW1 -> commonW2`), prioritizing and awaiting only the bundles that level needs — preventing missing recipes or scene-only textures/materials on slower machines.
- **Co-located WLoader & same-path guard**: `Loader.dll` and `commonW*` placed inside `OC2DIYLevel/` are no longer loaded twice, and `DuplicateCommonDialog` skips warning dialogs when both paths resolve to the exact same file on disk (including co-located `common04`). Genuine cross-directory duplicates still show the warning dialog, while preferring WLoader's copy over a stale duplicate in `OC2DIYLevel/`.

## Deutsch

- `common0*` und `commonW*` laden parallel mit gleicher Priorität im Hintergrund. Nur `common` (Cover und Vorlagen) lädt synchron; der Katalog wartet nicht.
- Vor dem Levelstart (Host, Einzelspieler, Gast und synchroner Fallback) werden alle direkten und indirekten Abhängigkeiten von Info-, Szenen- und gemeinsamen Paketen ermittelt. Nur die benötigten Pakete erhalten Vorrang und werden abgewartet, damit auch langsamere Rechner keine Rezepte, Materialien oder Texturen vermissen.
- Liegen WLoader-`Loader.dll` und `commonW*` im Ordner `OC2DIYLevel/`, werden sie nicht doppelt geladen. Warnungen für denselben Dateipfad (auch `common04`) entfallen; echte Duplikate in verschiedenen Ordnern werden weiterhin gemeldet, WLoader hat Vorrang.

## Français

- `common0*` et `commonW*` se chargent en parallèle en arrière-plan à priorité égale. Seul `common` (couvertures et modèles) est synchrone ; le catalogue n'attend pas.
- Avant l'entrée (hôte, solo, client, repli synchrone), toutes les dépendances directes et transitives des packs info, scène et partagés sont résolues. Seuls les packs nécessaires sont prioritaires et attendus, évitant les recettes, matériaux ou textures manquants sur les machines lentes.
- Si `Loader.dll` de WLoader et `commonW*` se trouvent dans `OC2DIYLevel/`, ils ne sont plus chargés deux fois. Pas d'alerte pour le même chemin (y compris `common04`) ; les vrais doublons entre dossiers restent signalés et WLoader est privilégié.

## Italiano

- `common0*` e `commonW*` vengono caricati in parallelo in background con pari priorità. Solo `common` (copertine e modelli) è sincrono; il catalogo non attende.
- Prima dell'ingresso (host, giocatore singolo, client e ripiego sincrono) vengono risolte tutte le dipendenze dirette e transitive dei pacchetti info, scena e condivisi. Si attende solo ciò che serve, con priorità maggiore, evitando ricette, materiali e texture mancanti sui PC più lenti.
- Se `Loader.dll` di WLoader e `commonW*` sono in `OC2DIYLevel/`, non vengono caricati due volte. Nessun avviso per lo stesso percorso (incluso `common04`); i duplicati reali tra cartelle vengono segnalati, preferendo WLoader.

## 한국어

- `common0*`와 `commonW*`를 동일 우선순위로 백그라운드에서 병렬 로드합니다. 필수 `common`(커버 및 템플릿)만 동기 로드하며 카탈로그 공개를 막지 않습니다.
- 입장 전(호스트, 싱글, 클라이언트 및 동기 대체 경로)에 정보·씬·공유 번들의 직접 및 전이 의존성을 확인하고 필요한 번들만 우선 로드하여 기다립니다. 저사양 PC에서 레시피, 머티리얼, 텍스처가 누락되는 문제를 방지합니다.
- WLoader의 `Loader.dll`과 `commonW*`가 `OC2DIYLevel/` 안에 있어도 중복 로드하지 않습니다. 같은 경로(`common04` 포함)의 경고는 생략하며 다른 폴더의 실제 중복은 경고하고 WLoader 파일을 우선합니다.

## Español (España)

- `common0*` y `commonW*` se cargan en paralelo en segundo plano con igual prioridad. Solo `common` (portadas y plantillas) es síncrono; el catálogo no espera.
- Antes de entrar (anfitrión, individual, cliente y alternativa síncrona) se resuelven todas las dependencias directas y transitivas de los paquetes info, escena y compartidos. Solo se priorizan y esperan los necesarios, evitando recetas, materiales o texturas ausentes en equipos lentos.
- Si `Loader.dll` de WLoader y `commonW*` están en `OC2DIYLevel/`, ya no se cargan dos veces. No hay aviso para una misma ruta (incluido `common04`); se avisa de duplicados reales entre carpetas y se prefiere WLoader.

## 简体中文

统一 `common0*` 与 `commonW*` 共享依赖包的后台并行加载与进图前传递依赖门禁，并修复将 `OC2DIYLevelRuntimeWLoader` 混装在 `OC2DIYLevel` 同目录时误报重复资源包的问题。

- **`common0*` 与 `commonW*` 同优先级后台并行加载**：启动仅同步加载必需的 `common`（封面与模板），其余 DIYLevel `common01..04`/`common01_textures` 与接管的 WLoader `commonW*` 统一在同一帧以相同优先级在后台并行加载，不再串行阻塞关卡集目录发布；每个包加载完成后立即单独结算。
- **进图前完整传递依赖门禁**：进入关卡（房主/单人异步准备、客机异步准备及同步回退路径）打开 `info_*` 之前，先解析关卡的 `info_*`、跨集 `info_*` 依赖、场景包 `s_*` 以及共享包之间的传递依赖闭包（例如 `common02/03/04 -> common01 -> common01_textures`、`commonW3/W5/W6 -> commonW1 -> commonW2`），仅提升并等待本关实际需要的共享包，解决低配机器在 `common0*` 未加载完时提前进图或仅场景引用材质/贴图导致的资源缺失。
- **同目录混装兼容与同路径兜底**：将 `Loader.dll` 与 `commonW*` 误装在 `OC2DIYLevel/` 同目录时不再重复加载同一批 `commonW*`，且 `DuplicateCommonDialog` 不再对同一磁盘路径（含同目录下的 `common04`）弹出要求清理文件的误报；跨目录存在两份同名 `common*` 时仍会正常警告，且优先加载 WLoader 侧的新包。

## 繁體中文

- `common0*` 與 `commonW*` 在同一幀以相同優先順序背景平行載入，僅必需的 `common`（封面及樣板）同步載入，不阻塞目錄發布。
- 進入關卡前（房主／單人、客機及同步回退）解析本關 `info_*`、跨集 `info_*`、場景包 `s_*` 及共享套件間的完整遞移相依關係（如 `common02/03/04 -> common01 -> common01_textures`、`commonW3/W5/W6 -> commonW1 -> commonW2`），只提升並等待實際所需套件，避免低階電腦遺失配方、材質及紋理。
- WLoader 的 `Loader.dll` 和 `commonW*` 混裝於 `OC2DIYLevel/` 時不再重複載入；同一路徑（含 `common04`）不再誤報。跨目錄真正重複仍警告，優先載入 WLoader 的版本。

## Русский

- `common0*` и `commonW*` загружаются параллельно в фоне с равным приоритетом. Синхронно загружается только `common` (обложки и шаблоны); каталог не ждёт.
- Перед входом (хост, одиночная игра, клиент и синхронный резервный путь) определяются все прямые и транзитивные зависимости информационных, сценовых и общих пакетов. Ожидаются и приоритизируются только нужные пакеты, предотвращая отсутствие рецептов, материалов и текстур на медленных ПК.
- Если `Loader.dll` WLoader и `commonW*` находятся в `OC2DIYLevel/`, повторной загрузки нет. Один и тот же путь (включая `common04`) не вызывает предупреждение. Настоящие дубликаты в разных папках по-прежнему отмечаются; приоритет у WLoader.

## 日本語

- `common0*` と `commonW*` を同じ優先度でバックグラウンド並列読み込みします。必須の `common`（カバーとテンプレート）のみ同期読み込みし、カタログ公開を妨げません。
- ステージ開始前（ホスト、ソロ、ゲスト、同期フォールバック）に info・シーン・共有バンドル間の直接および推移的依存関係を解決し、必要なものだけ優先して待機します。低スペック環境でのレシピ、マテリアル、テクスチャ欠落を防ぎます。
- WLoader の `Loader.dll` と `commonW*` が `OC2DIYLevel/` 内にあっても重複読み込みしません。同一パス（`common04` 含む）の誤警告を解消。別フォルダーの実際の重複は警告し、WLoader 側を優先します。

## Polski

- `common0*` i `commonW*` są ładowane równolegle w tle z równym priorytetem. Tylko `common` (okładki i szablony) ładuje się synchronicznie; katalog nie czeka.
- Przed wejściem (host, solo, klient i synchroniczna ścieżka awaryjna) rozpoznawane są wszystkie bezpośrednie i pośrednie zależności pakietów info, sceny i wspólnych. Priorytet i oczekiwanie dotyczą tylko potrzebnych pakietów, zapobiegając brakującym przepisom, materiałom i teksturom na wolniejszych komputerach.
- Gdy `Loader.dll` WLoader i `commonW*` są w `OC2DIYLevel/`, nie ładują się podwójnie. Ten sam plik (w tym `common04`) nie wywołuje ostrzeżenia, prawdziwe duplikaty między folderami nadal tak; preferowany jest WLoader.

## Português (Brasil)

- `common0*` e `commonW*` carregam em paralelo em segundo plano com a mesma prioridade. Apenas `common` (capas e modelos) carrega de forma síncrona; o catálogo não espera.
- Antes da entrada (anfitrião, solo, cliente e alternativa síncrona), são resolvidas todas as dependências diretas e transitivas dos pacotes info, cena e compartilhados. Só os necessários são priorizados e aguardados, evitando receitas, materiais ou texturas ausentes em PCs lentos.
- Se o `Loader.dll` do WLoader e `commonW*` estiverem em `OC2DIYLevel/`, não carregam duas vezes. O mesmo caminho (inclusive `common04`) não gera aviso; duplicatas reais entre pastas continuam sinalizadas, com preferência pelo WLoader.

# 1.9.10

## English

Shows a native warning dialog when any `common*` asset bundle (including `common`, `common01..04`, `commonW*`) is loaded twice, listing the duplicate filenames and folders and logging the full paths to BepInEx so old or redundant files can be removed.

## Deutsch

Zeigt bei doppeltem Laden eines `common*`-Ressourcenpakets (einschließlich `common`, `common01..04`, `commonW*`) eine Spielwarnung mit Dateinamen und Ordnern an. Vollständige Pfade stehen im BepInEx-Log, um alte oder überflüssige Dateien zu entfernen.

## Français

Affiche un avertissement natif si un pack `common*` (dont `common`, `common01..04`, `commonW*`) est chargé deux fois, avec les noms et dossiers. Les chemins complets sont consignés dans BepInEx pour supprimer les anciens fichiers ou doublons.

## Italiano

Mostra un avviso nativo se un pacchetto `common*` (inclusi `common`, `common01..04`, `commonW*`) viene caricato due volte, elencando file e cartelle. I percorsi completi nel log BepInEx facilitano la rimozione di file vecchi o superflui.

## 한국어

모든 `common*` 번들(`common`, `common01..04`, `commonW*` 포함)이 중복 로드되면 게임 경고창에 파일명과 폴더를 표시합니다. 전체 경로를 BepInEx 로그에 기록하여 이전 또는 불필요한 파일을 제거할 수 있습니다.

## Español (España)

Muestra un aviso nativo al cargar dos veces cualquier paquete `common*` (incluidos `common`, `common01..04`, `commonW*`), con los nombres y carpetas. El registro de BepInEx incluye las rutas completas para eliminar archivos antiguos o redundantes.

## 简体中文

检测到任意 `common*` 资源包（含 `common`、`common01..04`、`commonW*`）重复加载时弹出游戏原生警告框，列出重复文件名与所在目录，并在 BepInEx 日志记录完整路径，便于清理旧版或多余文件。

## 繁體中文

偵測到任何 `common*` 資源套件（含 `common`、`common01..04`、`commonW*`）重複載入時，顯示遊戲原生警告視窗，列出檔名與資料夾，並於 BepInEx 日誌記錄完整路徑，方便清理舊版或多餘檔案。

## Русский

При повторной загрузке любого пакета `common*` (включая `common`, `common01..04`, `commonW*`) появляется игровое предупреждение с именами файлов и папками. Полные пути записываются в журнал BepInEx для удаления старых и лишних файлов.

## 日本語

任意の `common*` バンドル（`common`、`common01..04`、`commonW*` を含む）が重複読み込みされた際、ゲーム標準の警告にファイル名とフォルダーを表示します。BepInEx ログに完全なパスも記録し、旧版や不要ファイルを削除しやすくします。

## Polski

Przy podwójnym wczytaniu dowolnego pakietu `common*` (w tym `common`, `common01..04`, `commonW*`) pojawia się ostrzeżenie gry z nazwami plików i folderów. Pełne ścieżki trafiają do logu BepInEx, aby ułatwić usunięcie starych lub zbędnych plików.

## Português (Brasil)

Exibe um aviso nativo quando qualquer pacote `common*` (incluindo `common`, `common01..04`, `commonW*`) é carregado duas vezes, listando nomes e pastas. Os caminhos completos ficam no log do BepInEx para facilitar a remoção de arquivos antigos ou redundantes.

# 1.9.9

## English

Fixes 1.9.8 being unusable with OC2DIYLevel 0.10.0 and 0.11.0 (0.11.1 was unaffected).

- Cause: the 1.9.8 entry reference check read fields that only exist in 0.11.1 — `recipeListSOs` for dynamic levels, `scriptedRecipes` for scripted ones, and `hordeLevelConfig`/`hordeWaveDataSOs` plus their types for horde levels. The 0.10 and 0.11 `LevelEditorStub` has no such members, so the check failed when entering a level there.
- Those members are now read by name through reflection: on 0.11.1 the phase recipe lists, scripted recipes and horde waves/enemies/recipes are still validated; on 0.10 and 0.11 the absent structures are skipped and the remaining checks (recipes, `includeRecipeMatchLists`, optional items, ingredients, cooking steps) are unchanged.
- One DLL now serves 0.10.0, 0.11.0 and 0.11.1 without swapping files.

## Deutsch

Behebt die Inkompatibilität von 1.9.8 mit OC2DIYLevel 0.10.0 und 0.11.0 (0.11.1 war nicht betroffen). Die beim Levelstart geprüften Felder für dynamische, skriptgesteuerte und Horde-Level existieren erst ab 0.11.1 und werden jetzt per Reflexion gelesen. Fehlende Felder werden in älteren Versionen übersprungen; alle übrigen Referenzprüfungen bleiben erhalten. Eine DLL unterstützt 0.10.0, 0.11.0 und 0.11.1.

## Français

Corrige l'incompatibilité de 1.9.8 avec OC2DIYLevel 0.10.0 et 0.11.0 (0.11.1 n'était pas touchée). Les champs des niveaux dynamiques, scriptés et Horde n'existent que depuis 0.11.1 et sont désormais lus par réflexion. Les champs absents sont ignorés sur les versions anciennes ; les autres vérifications restent intactes. Une seule DLL prend en charge 0.10.0, 0.11.0 et 0.11.1.

## Italiano

Risolve l'incompatibilità di 1.9.8 con OC2DIYLevel 0.10.0 e 0.11.0 (0.11.1 non era interessata). I campi dei livelli dinamici, scriptati e Orda esistono solo da 0.11.1 e ora sono letti tramite reflection. I campi assenti vengono ignorati nelle versioni precedenti; le altre verifiche restano invariate. Un'unica DLL supporta 0.10.0, 0.11.0 e 0.11.1.

## 한국어

1.9.8이 OC2DIYLevel 0.10.0 및 0.11.0에서 작동하지 않는 문제를 수정합니다(0.11.1은 영향 없음). 0.11.1에만 있는 동적·스크립트·호드 레벨 필드를 리플렉션으로 읽고 이전 버전에서는 없는 필드를 건너뜁니다. 나머지 참조 검증은 그대로 유지합니다. 동일 DLL로 0.10.0, 0.11.0, 0.11.1을 지원합니다.

## Español (España)

Corrige la incompatibilidad de 1.9.8 con OC2DIYLevel 0.10.0 y 0.11.0 (0.11.1 no estaba afectada). Los campos de niveles dinámicos, con scripts y de Horda solo existen desde 0.11.1 y ahora se leen por reflexión. Se omiten los campos ausentes en versiones anteriores sin alterar las demás comprobaciones. Una sola DLL admite 0.10.0, 0.11.0 y 0.11.1.

## 简体中文

修复 1.9.8 无法与 OC2DIYLevel 0.10.0、0.11.0 搭配使用的问题（0.11.1 不受影响）。

- 原因：1.9.8 的进图引用校验直接读取了只有 0.11.1 才有的关卡结构——动态关卡的 `recipeListSOs`、脚本关卡的 `scriptedRecipes`、持久战关卡的 `hordeLevelConfig`/`hordeWaveDataSOs` 及相关类型。0.10、0.11 的 `LevelEditorStub` 没有这些成员，插件在这些版本上进入关卡时校验失败。
- 这些成员改为按名称反射读取：0.11.1 上照旧校验阶段配方、脚本配方和持久战波次/敌人/配方；0.10、0.11 上自动跳过不存在的结构，其余引用校验（配方、`includeRecipeMatchLists`、可选配方、食材、烹饪步骤）不受影响。
- 同一个 DLL 同时支持 0.10.0、0.11.0、0.11.1，无需按版本更换。

## 繁體中文

修正 1.9.8 無法搭配 OC2DIYLevel 0.10.0、0.11.0 使用的問題（0.11.1 不受影響）。
- 進關參照驗證曾直接讀取僅 0.11.1 存在的動態關卡 `recipeListSOs`、腳本關卡 `scriptedRecipes`、持久戰 `hordeLevelConfig`／`hordeWaveDataSOs` 等成員。
- 改為依名稱反射讀取；0.11.1 照舊驗證配方與波次等，舊版略過不存在的結構，其餘參照驗證不變。
- 同一 DLL 支援 0.10.0、0.11.0、0.11.1。

## Русский

Исправлена несовместимость 1.9.8 с OC2DIYLevel 0.10.0 и 0.11.0 (0.11.1 не затронута). Поля динамических, сценарных уровней и режима орды существуют только с 0.11.1 и теперь читаются через рефлексию. Отсутствующие поля пропускаются на старых версиях; остальные проверки ссылок сохранены. Одна DLL работает с 0.10.0, 0.11.0 и 0.11.1.

## 日本語

1.9.8 が OC2DIYLevel 0.10.0、0.11.0 で動作しない問題を修正しました（0.11.1 は影響なし）。0.11.1 固有の動的・スクリプト・ホードステージのフィールドをリフレクションで読み取り、旧版では存在しないものをスキップします。ほかの参照検証は変更せず、1つの DLL が 0.10.0、0.11.0、0.11.1 に対応します。

## Polski

Naprawiono niezgodność 1.9.8 z OC2DIYLevel 0.10.0 i 0.11.0 (0.11.1 nie była dotknięta). Pola poziomów dynamicznych, skryptowych i hordy istnieją dopiero od 0.11.1 i są teraz odczytywane przez refleksję. Brakujące pola są pomijane w starszych wersjach; pozostałe kontrole odwołań pozostają bez zmian. Jeden DLL obsługuje 0.10.0, 0.11.0 i 0.11.1.

## Português (Brasil)

Corrige a incompatibilidade da 1.9.8 com OC2DIYLevel 0.10.0 e 0.11.0 (0.11.1 não era afetada). Campos de fases dinâmicas, com scripts e de Horda existem apenas na 0.11.1 e agora são lidos por reflexão. Campos ausentes são ignorados nas versões antigas; as demais verificações permanecem. Uma única DLL atende 0.10.0, 0.11.0 e 0.11.1.

# 1.9.8

## English

**Known bug:** Incompatible with OC2DIYLevel 0.10 and 0.11.

Fixes level entry failing with "required DIYLevel resource failed" when a Web-exported level is entered before the shared web dependency packs finish loading.

- Takes over the WLoader `commonW*` shared dependency loads: instead of waiting for its serial background queue, FastInit loads every shared pack in parallel right after the startup catalogue, and WLoader skips its own loads so nothing is loaded twice. Publication of the level-set list is not delayed.
- Entry waits only for the dependency bundles **that level references**: the level's info bundle and scene bundle cross-bundle references are mapped to specific `commonW*` and DIYLevel `common01..04`/`common*_textures` files, and only the ones not ready yet are waited for. Still-pending requests get raised priority and other packs keep loading in the background without blocking entry. Here star_6 needs commonW1/2/3 and no longer waits for the unrelated commonW4/5/6; levels that reference no shared pack (test_level, oc1_story) wait for nothing.
- DIYLevel `common*` bundles are loaded before the level list is published and stay resident for the session, so they normally never participate in the wait; if a startup load failed, entry requests the missing bundle itself instead of failing with a resource error.
- The wait is visible and bounded: the corner label shows `common asset files x/y percent` (percent from the requests' own progress; the label sizes itself to its text and is no longer clipped). The wait ends on the configured timeout (default 60 s, `WLoaderSharedBundleWaitTimeoutSeconds`) or 20 s without progress, turning into the precise failure dialog instead of a silent freeze.
- Validation covers every reference array SetupConfig consumes: recipes, phase recipes (`recipeListSOs`), `includeRecipeMatchLists`, optional items, ingredients, cooking steps, per-player scripted recipes, and horde waves/enemies/recipes. Once the bundles are ready the level info is reloaded so the references resolve; a failure is reported only when they still cannot be resolved, and the message lists the unresolved fields and counts, e.g. `includeRecipeMatchLists=8`.
- The takeover also works when the loader type moves into a namespace (looked up by simple type name); if the loader's contract changes, it degrades to observing the loader's own loads instead of interfering.
- New settings (`[Loading]`, applied on restart):
  - `TakeOverWLoaderSharedBundles` (default `true`): take over shared pack loading; disable to restore native WLoader scheduling.
  - `WLoaderSharedBundleWaitTimeoutSeconds` (default `60`): maximum entry wait for the needed dependency bundles.

## Deutsch

**Bekannter Fehler:** Nicht kompatibel mit OC2DIYLevel 0.10 und 0.11.

Behebt fehlgeschlagene Web-Level-Starts, wenn gemeinsame Abhängigkeiten noch laden.
- FastInit übernimmt `commonW*` von WLoader und lädt nach der Katalogisierung parallel ohne Duplikate. Nur tatsächlich benötigte Pakete aus Info- und Szenenreferenzen (`commonW*`, `common01..04`, `common*_textures`) werden priorisiert und abgewartet. Nicht benötigte laden weiter; fehlgeschlagene `common*`-Ladevorgänge werden erneut angefordert.
- Die Eckanzeige `common asset files x/y` zeigt echten Fortschritt; nach 60 s (konfigurierbar) oder 20 s Stillstand erscheint ein genauer Fehler. Nach Laden werden Info und alle Rezept-, Zutaten-, Kochschritt-, Skript- und Horde-Referenzen erneut geprüft; fehlende Felder und Anzahlen werden gemeldet.
- Namensraumänderungen von WLoader werden unterstützt; bei geänderter Schnittstelle bleibt WLoader selbst zuständig.
- Einstellungen unter `[Loading]` (Neustart): `TakeOverWLoaderSharedBundles` (standardmäßig `true`, deaktivieren für Originalverhalten); `WLoaderSharedBundleWaitTimeoutSeconds` (Standard `60`).

## Français

**Problème connu :** Incompatible avec OC2DIYLevel 0.10 et 0.11.

Corrige l'échec d'entrée dans les niveaux exportés via le Web lorsque les dépendances chargent encore.
- FastInit reprend les `commonW*` de WLoader et les charge en parallèle après le catalogue sans doublons. Seuls les packs référencés par les infos et la scène (`commonW*`, `common01..04`, `common*_textures`) sont prioritaires et attendus. Les autres continuent en arrière-plan ; les `common*` ayant échoué sont redemandés.
- L'indicateur `common asset files x/y` affiche la progression réelle ; après 60 s (réglable) ou 20 s sans progrès, une erreur détaillée apparaît. Après chargement, les infos et toutes les références de recettes, ingrédients, cuisson, scripts et Horde sont revérifiées, avec champs manquants et quantités en cas d'échec.
- Gère les changements d'espace de noms de WLoader ; si l'interface change, WLoader reprend son propre chargement.
- Réglages `[Loading]` (redémarrage) : `TakeOverWLoaderSharedBundles` (`true` par défaut, désactiver pour le comportement d'origine), `WLoaderSharedBundleWaitTimeoutSeconds` (`60` par défaut).

## Italiano

**Problema noto:** incompatibile con OC2DIYLevel 0.10 e 0.11.

Risolve l'ingresso fallito nei livelli esportati via Web prima che le dipendenze siano pronte.
- FastInit gestisce i `commonW*` di WLoader e li carica in parallelo dopo il catalogo senza duplicati. Solo i pacchetti referenziati da info e scena (`commonW*`, `common01..04`, `common*_textures`) ricevono priorità e vengono attesi. Gli altri continuano in background; i `common*` non caricati vengono richiesti nuovamente.
- `common asset files x/y` mostra il progresso reale; dopo 60 s (configurabile) o 20 s senza progresso appare un errore preciso. Dopo il caricamento si ricontrollano info e riferimenti a ricette, ingredienti, cottura, script e Orda, indicando campi e quantità mancanti.
- Supporta i cambi di namespace di WLoader; se cambia l'interfaccia, lascia caricare WLoader.
- Impostazioni `[Loading]` (riavvio): `TakeOverWLoaderSharedBundles` (default `true`, disattivare per il comportamento originale); `WLoaderSharedBundleWaitTimeoutSeconds` (default `60`).

## 한국어

**알려진 문제:** OC2DIYLevel 0.10 및 0.11과 호환되지 않습니다.

공유 의존성이 준비되기 전에 웹에서 내보낸 레벨에 입장할 때 발생하는 오류를 수정합니다.
- FastInit이 WLoader의 `commonW*`를 인수하여 카탈로그 생성 후 병렬 로드합니다(중복 없음). 정보·씬 참조에 필요한 `commonW*`, `common01..04`, `common*_textures`만 우선 로드하고 기다립니다. 나머지는 백그라운드 로드하며 실패한 `common*`는 다시 요청합니다.
- `common asset files x/y`에 실제 진행률이 표시됩니다. 60초(설정 가능) 또는 20초간 진행이 없으면 상세 오류를 표시합니다. 로드 후 정보와 레시피·재료·조리 단계·스크립트·호드 참조를 다시 확인하고 누락 필드와 수량을 표시합니다.
- WLoader 네임스페이스 변경을 지원하며 인터페이스가 변경되면 자체 로딩에 맡깁니다.
- `[Loading]` 설정(재시작 필요): `TakeOverWLoaderSharedBundles`(기본 `true`, 끄면 원래 방식), `WLoaderSharedBundleWaitTimeoutSeconds`(기본 `60`).

## Español (España)

**Problema conocido:** incompatible con OC2DIYLevel 0.10 y 0.11.

Corrige fallos al entrar en niveles exportados desde la web antes de que se carguen las dependencias.
- FastInit toma el control de `commonW*` de WLoader y los carga en paralelo tras el catálogo sin duplicados. Solo se priorizan y esperan los paquetes referenciados por info y escena (`commonW*`, `common01..04`, `common*_textures`). Los demás siguen en segundo plano; se vuelven a solicitar los `common*` que fallaron.
- `common asset files x/y` muestra el progreso real. Tras 60 s (configurable) o 20 s sin avance aparece un error detallado. Al terminar se recargan los datos y se comprueban todas las referencias de recetas, ingredientes, cocina, scripts y Horda, indicando campos y cantidades ausentes.
- Admite cambios de espacio de nombres de WLoader; si cambia la interfaz, deja que WLoader cargue por su cuenta.
- Ajustes `[Loading]` (reinicio): `TakeOverWLoaderSharedBundles` (predeterminado `true`, desactivar para comportamiento original); `WLoaderSharedBundleWaitTimeoutSeconds` (predeterminado `60`).

## 简体中文

**已知问题：** 不兼容 OC2DIYLevel 0.10 和 0.11。

修复快速进入使用 Web 导出关卡时，共享依赖包尚未加载完成导致的进图失败（弹"必需的 DIYLevel 资源加载或使用失败"）。

- 接管 WLoader 的 `commonW*` 共享依赖包加载：不再等它自己的串行后台队列，FastInit 在启动编目后并行加载全部共享包，WLoader 侧检查直接跳过，不会重复加载；关卡集列表的发布不受影响。
- 进图只等**该关卡引用的依赖包**：入口时解析关卡 info bundle 与场景 bundle 的跨包引用，映射到具体的 `commonW*` 与 DIYLevel `common01..04`/`common*_textures` 文件，只等尚未就绪的那些；仍未完成的请求会提升优先级，其余包继续后台加载、不阻塞进图。实测 star_6 只需 commonW1/2/3，不再等无关的 commonW4/5/6；不引用共享包的关卡（如 test_level、oc1_story）零等待。
- DIYLevel 的 `common*` 在发布关卡列表前已加载且整局不卸载，正常不会参与等待；若某次启动加载失败，入口会**自行补发加载**，而不是直接报资源缺失。
- 等待过程可见且不会卡死：右上角角标显示 `common asset files x/y 百分比`（百分比取自加载请求的真实进度，标签宽度随文字自适应，不再截断）；总超时（默认 60 秒，`WLoaderSharedBundleWaitTimeoutSeconds` 可调）或连续 20 秒进度无变化时放弃等待，转精确失败弹窗。
- 引用校验覆盖 SetupConfig 消费的全部数组：配方、阶段配方（`recipeListSOs`）、`includeRecipeMatchLists`、可选配方、食材、烹饪步骤、每人数脚本配方、持久战波次/敌人/配方。共享包就绪后重载关卡信息使引用重新解析；只有重载后仍无法解析（共享包缺失或损坏）才报错，错误信息列出未解析字段及数量，如 `includeRecipeMatchLists=8`。
- WLoader 版本升级后类名带命名空间也能正确接管（按类型简单名查找）；接口契约变化时自动退化为仅观察、由其自行加载，不影响进图。
- 新增配置（`[Loading]` 段，改后重启生效）：
  - `TakeOverWLoaderSharedBundles`（默认 `true`）：接管共享包加载；关掉即恢复 WLoader 原生行为。
  - `WLoaderSharedBundleWaitTimeoutSeconds`（默认 `60`）：进图等待所需依赖包的总超时。

## 繁體中文

**已知問題：** 不相容 OC2DIYLevel 0.10 與 0.11。

修正快速進入 Web 匯出關卡時共享相依套件尚未完成載入造成的失敗。
- 接管 WLoader 的 `commonW*`，啟動編目後平行載入，避免重複且不影響關卡集發布。
- 依 info 與場景跨套件參照只等待本關所需 `commonW*`、`common01..04`／`common*_textures`，未完成請求提升優先順序。star_6 僅需 commonW1/2/3；無參照的 test_level、oc1_story 零等待。啟動載入失敗的 `common*` 會自動重新請求。
- `common asset files x/y` 顯示真實百分比並自動調整寬度；預設 60 秒逾時或 20 秒無進展後顯示詳細失敗訊息。
- 重新載入關卡資訊，驗證配方、階段配方、`includeRecipeMatchLists`、可選配方、食材、烹飪步驟、各人數腳本配方與持久戰波次／敵人／配方，失敗時列出欄位及數量。
- 支援 WLoader 命名空間變更；介面契約變更時改為觀察原生載入。
- `[Loading]` 設定（重新啟動生效）：`TakeOverWLoaderSharedBundles`（預設 `true`，關閉恢復原生行為）；`WLoaderSharedBundleWaitTimeoutSeconds`（預設 `60`，進關總等待秒數）。

## Русский

**Известная ошибка:** несовместимость с OC2DIYLevel 0.10 и 0.11.

Исправлен сбой входа на экспортированные через Web уровни до загрузки общих зависимостей.
- FastInit перехватывает `commonW*` WLoader и загружает их параллельно после каталога без дублей. Приоритет и ожидание только для пакетов, на которые ссылаются info и сцена (`commonW*`, `common01..04`, `common*_textures`). Остальные загружаются в фоне; не загруженные `common*` запрашиваются снова.
- `common asset files x/y` показывает реальный прогресс. Через 60 с (настраивается) или 20 с без прогресса выводится подробная ошибка. После загрузки повторно проверяются данные и ссылки на рецепты, ингредиенты, приготовление, скрипты и орду, с указанием недостающих полей и количества.
- Поддерживается изменение пространства имён WLoader; при изменении интерфейса загрузкой занимается сам WLoader.
- Настройки `[Loading]` (перезапуск): `TakeOverWLoaderSharedBundles` (по умолчанию `true`, выключить для исходного поведения); `WLoaderSharedBundleWaitTimeoutSeconds` (по умолчанию `60`).

## 日本語

**既知の不具合：** OC2DIYLevel 0.10、0.11 には対応していません。

共有依存バンドルが準備される前に Web エクスポートステージへ入ると失敗する問題を修正します。
- FastInit が WLoader の `commonW*` を引き継ぎ、カタログ作成後に重複なく並列読み込みします。info・シーンが参照する `commonW*`、`common01..04`、`common*_textures` のみ優先して待機し、ほかはバックグラウンドで継続します。失敗した `common*` は再要求します。
- `common asset files x/y` に実際の進捗を表示。60秒（設定可）または20秒間進捗がない場合に詳細エラーを表示します。読み込み後に情報を再読み込みし、レシピ、食材、調理手順、スクリプト、ホードの参照を検証し、不足フィールドと件数を通知します。
- WLoader の名前空間変更に対応し、インターフェース変更時は WLoader 自身の読み込みに任せます。
- `[Loading]` 設定（再起動が必要）：`TakeOverWLoaderSharedBundles`（既定 `true`、無効で従来動作）、`WLoaderSharedBundleWaitTimeoutSeconds`（既定 `60`）。

## Polski

**Znany błąd:** brak zgodności z OC2DIYLevel 0.10 i 0.11.

Naprawiono błąd wejścia na poziomy eksportowane przez Web przed załadowaniem wspólnych zależności.
- FastInit przejmuje `commonW*` WLoader i ładuje równolegle po katalogu bez duplikatów. Priorytet i oczekiwanie dotyczą tylko pakietów, do których odwołują się info i scena (`commonW*`, `common01..04`, `common*_textures`). Reszta ładuje się w tle; nieudane ładowania `common*` są ponawiane.
- `common asset files x/y` pokazuje rzeczywisty postęp; po 60 s (konfigurowalne) lub 20 s bez postępu pojawia się szczegółowy błąd. Po załadowaniu ponownie wczytywane są informacje i sprawdzane odwołania do przepisów, składników, gotowania, skryptów i hordy, z brakującymi polami i liczbami.
- Obsługuje zmianę przestrzeni nazw WLoader; przy zmianie interfejsu pozostawia ładowanie WLoaderowi.
- Ustawienia `[Loading]` (restart): `TakeOverWLoaderSharedBundles` (domyślnie `true`, wyłącz dla oryginalnego działania), `WLoaderSharedBundleWaitTimeoutSeconds` (domyślnie `60`).

## Português (Brasil)

**Problema conhecido:** incompatível com OC2DIYLevel 0.10 e 0.11.

Corrige falhas ao entrar em fases exportadas pela web antes do carregamento das dependências compartilhadas.
- FastInit assume os `commonW*` do WLoader e carrega em paralelo após o catálogo, sem duplicatas. Só prioriza e aguarda pacotes referenciados pelo info e pela cena (`commonW*`, `common01..04`, `common*_textures`). Os demais seguem em segundo plano; solicita novamente os `common*` que falharam.
- `common asset files x/y` mostra progresso real; após 60 s (configurável) ou 20 s sem progresso aparece um erro detalhado. Depois da carga, recarrega os dados e verifica todas as referências de receitas, ingredientes, cocção, scripts e Horda, indicando campos e quantidades ausentes.
- Suporta mudanças de namespace do WLoader; se a interface mudar, deixa o carregamento por conta do WLoader.
- Configurações `[Loading]` (reinício): `TakeOverWLoaderSharedBundles` (padrão `true`, desative para comportamento original); `WLoaderSharedBundleWaitTimeoutSeconds` (padrão `60`).

# 1.9.7

## English

Startup checking no longer blocks already-prepared level sets: sets needing no conversion appear in "More Levels" first, and published sets can be entered while conversion still runs.

- Sets needing no conversion (previously checked, or already raw/LZ4 layouts) publish first: startup catalogues and publishes every no-work set in directory order before processing sets that still need LZMA conversion, so ready sets are no longer stuck behind large conversions queued ahead of them. The completed "More Levels" list still matches directory order (later conversions insert at their directory position, rebuilding the open menu).
- Only LZMA data still triggers conversion (native LZMA decode is slow); raw/LZ4 layouts decode fast enough and are kept as-is instead of being rewritten to LZ4HC (logged as a separate fast count). Conversions that do trigger still produce LZ4HC.
- Published sets can be entered and previewed while conversion (`DIY info checking`) is still running: gating moves from a global block for the whole checking phase to per-file/per-set blocking, waiting only for files the active batch still owns. A cross-set dependency held open by the game that makes a replacement fail still keeps the original and retries next startup (content-equivalent, no side effects).
- Fixes the corner label flickering rapidly between checking and loading states: the checking text is debounced for 0.5 s, and level entry progress now outranks background checking.

## Deutsch

- Sets ohne Konvertierungsbedarf erscheinen zuerst in „More Levels“; die endgültige Reihenfolge bleibt die Ordnerreihenfolge.
- Nur LZMA wird noch zu LZ4HC konvertiert; raw/LZ4 bleiben unverändert.
- Bereits veröffentlichte Sets können während `DIY info checking` gespielt und angesehen werden. Nur Dateien im aktiven Konvertierungsbatch werden blockiert. Bei gesperrten Dateien bleibt das Original erhalten, erneuter Versuch beim nächsten Start.
- Die Eckanzeige flackert nicht mehr (0,5 s Entprellung); Level-Ladefortschritt hat Vorrang.

## Français

- Les ensembles sans conversion apparaissent d'abord dans « More Levels » ; l'ordre final reste celui des dossiers.
- Seuls les fichiers LZMA sont convertis en LZ4HC ; raw/LZ4 restent inchangés.
- Les ensembles publiés sont jouables et prévisualisables pendant `DIY info checking`. Seuls les fichiers du lot actif bloquent ; un fichier verrouillé reste intact et sera réessayé au prochain démarrage.
- L'indicateur ne clignote plus (temporisation 0,5 s) ; priorité à la progression d'entrée.

## Italiano

- I gruppi che non richiedono conversione appaiono per primi in «More Levels»; l'ordine finale resta quello delle cartelle.
- Solo LZMA viene convertito in LZ4HC; raw/LZ4 rimangono invariati.
- I gruppi pubblicati sono giocabili e visualizzabili durante `DIY info checking`. Si attendono solo file del batch attivo; i file bloccati rimangono intatti e vengono riprovati al prossimo avvio.
- Indicatore senza sfarfallio (ritardo 0,5 s); priorità al progresso d'ingresso.

## 한국어

- 변환이 필요 없는 세트를 먼저 «More Levels»에 표시하고 최종 순서는 디렉터리 순서와 같습니다.
- LZMA만 LZ4HC로 변환하고 raw/LZ4는 유지합니다.
- `DIY info checking` 중 공개된 세트의 입장과 미리보기가 가능합니다. 활성 변환 배치의 파일만 기다리며 잠긴 파일은 원본을 유지하고 다음 실행 때 재시도합니다.
- 우측 상단 표시의 깜빡임을 수정(0.5초 디바운스)하고 입장 진행률을 우선 표시합니다.

## Español (España)

- Los conjuntos que no requieren conversión aparecen primero en «More Levels»; el orden final sigue siendo el de las carpetas.
- Solo LZMA se convierte a LZ4HC; raw/LZ4 se conservan.
- Se puede jugar y previsualizar conjuntos publicados durante `DIY info checking`. Solo se esperan archivos del lote activo; si un archivo está bloqueado, se conserva el original y se reintenta al iniciar.
- El indicador deja de parpadear (retardo de 0,5 s) y prioriza el progreso de entrada.

## 简体中文

启动检查不再阻塞已就绪的关卡集：无需转换的集合优先出现在"更多关卡"，转换期间即可进入已发布的关卡。

- 无需转换的关卡集（此前已检查过或本就是 raw/LZ4 布局）优先发布：启动先按目录序编目发布所有无需转换的集合，再处理需要 LZMA 转换的集合，已就绪的集合不再被排在后面的大转换卡住。最终"更多关卡"列表顺序仍与目录顺序一致（需要转换的集合稍后插入其目录位置，菜单相应重建）。
- 仅 LZMA 数据仍触发转换（原生 LZMA 解压慢）；raw/LZ4 布局解压已足够快，保留原文件不再转换为 LZ4HC（日志计为 fast 项）。触发转换的产物仍为 LZ4HC。
- 转换（`DIY info checking`）期间即可进入、预览已发布的关卡集：门禁从"整个检查期间全局阻塞"改为按文件/按集合阻塞，只有活动批次仍持有的文件才等待。跨集合依赖若被游戏占用导致替换失败，仍保留原文件并下次启动重试（内容等价，无副作用）。
- 修复右上角角标在 checking 与加载状态间疯狂闪烁：checking 文案加入 0.5 秒防抖，进图进度优先级提升到后台 checking 之上。

## 繁體中文

- 無須轉換的關卡集優先出現在「更多關卡」，最終仍依目錄順序排列。
- 僅 LZMA 觸發 LZ4HC 轉換，raw/LZ4 保留原檔。
- `DIY info checking` 期間可進入及預覽已發布關卡集，只等待活動批次持有的檔案。跨集檔案遭鎖定而替換失敗時保留原檔，下次啟動重試。
- 修正右上角角標閃爍（0.5 秒防抖），進關進度優先於背景檢查。

## Русский

- Наборы без необходимости преобразования первыми появляются в «More Levels»; итоговый порядок соответствует папкам.
- Только LZMA преобразуется в LZ4HC; raw/LZ4 остаются без изменений.
- Опубликованные наборы доступны для игры и просмотра во время `DIY info checking`. Ожидаются только файлы активной партии; заблокированные оригиналы сохраняются, повторная попытка при следующем запуске.
- Индикатор больше не мигает (задержка 0,5 с); прогресс входа приоритетнее.

## 日本語

- 変換不要のセットが先に「More Levels」に表示され、最終順序はフォルダー順のままです。
- LZMA のみ LZ4HC に変換し、raw/LZ4 はそのまま保持します。
- `DIY info checking` 中も公開済みセットのプレイ・プレビューが可能。変換中のファイルだけ待機し、ロックされたファイルは元のまま次回起動時に再試行します。
- 右上表示のちらつきを修正（0.5秒の遅延）し、ステージ開始の進捗を優先します。

## Polski

- Zestawy niewymagające konwersji pojawiają się najpierw w „More Levels”; ostateczna kolejność odpowiada folderom.
- Tylko LZMA jest konwertowane do LZ4HC; raw/LZ4 pozostają bez zmian.
- W opublikowanych zestawach można grać i wyświetlać podglądy podczas `DIY info checking`. Czekają tylko pliki aktywnej partii; zablokowany oryginał pozostaje, próba zostanie ponowiona przy następnym starcie.
- Wskaźnik nie migocze (opóźnienie 0,5 s); postęp wejścia ma priorytet.

## Português (Brasil)

- Conjuntos sem necessidade de conversão aparecem primeiro em “More Levels”; a ordem final segue as pastas.
- Só LZMA é convertido para LZ4HC; raw/LZ4 são preservados.
- Conjuntos publicados podem ser jogados e visualizados durante `DIY info checking`. Só arquivos do lote ativo bloqueiam; se um arquivo estiver travado, o original é mantido e uma nova tentativa ocorrerá ao iniciar.
- O indicador deixa de piscar (atraso de 0,5 s) e prioriza o progresso de entrada.

# 1.9.6

## English

Fixes the new plugin never loading — and never showing the uninstall dialog — when a legacy 1.3 DLL coexists.

## Deutsch

Behebt, dass die neue Version neben einer alten 1.3-DLL weder geladen wird noch die Deinstallationswarnung zeigt.

## Français

Corrige l'absence de chargement de la nouvelle version et de l'alerte de désinstallation lorsqu'une ancienne DLL 1.3 est présente.

## Italiano

Corregge il mancato caricamento e avviso di disinstallazione della nuova versione in presenza di una vecchia DLL 1.3.

## 한국어

기존 1.3 DLL이 함께 설치된 경우 새 플러그인이 로드되지 않고 제거 안내도 표시되지 않는 문제를 수정합니다.

## Español (España)

Corrige que la nueva versión no se cargue ni muestre el aviso de desinstalación al coexistir con una DLL antigua 1.3.

## 简体中文

修复旧版 1.3 DLL 共存时新版完全不加载、也不弹卸载提示的问题。

## 繁體中文

修正舊版 1.3 DLL 共存時新版完全不載入，也不顯示卸載提示的問題。

## Русский

Исправлено отсутствие загрузки новой версии и уведомления об удалении при наличии старой DLL 1.3.

## 日本語

旧版 1.3 DLL が共存する場合に新版が読み込まれず、アンインストール案内も表示されない問題を修正しました。

## Polski

Naprawiono brak ładowania nowej wersji i brak komunikatu o odinstalowaniu przy obecności starszej DLL 1.3.

## Português (Brasil)

Corrige a falha em carregar a nova versão e exibir o aviso de desinstalação quando há uma DLL antiga 1.3.

# 1.9.5

## English

Startup preparation now fills the "More Levels" menu progressively, and a still-installed standalone ResourceReadFailureBlocker is detected.

- Startup conversion (`DIY info checking`) and cataloguing run as a per-set pipeline: a set appears in the "More Levels" menu as soon as its own files are converted and catalogued, with a "loading x/y" header, instead of everything appearing after the last set. The corner label shows file progress during conversion and set progress during cataloguing.
- Conversion and cataloguing stay strictly serial per set (all workers exited and the work directory cleaned before that set's catalog request); no new concurrency is introduced, and entry/preview gating between conversion batches is unchanged. A first-conversion startup may take slightly longer overall (cross-set conversion parallelism is lost); startups with everything already converted are unaffected.
- A still-installed standalone ResourceReadFailureBlocker DLL (GUID `com.ch3ngyz.plugin.overcooked2.diylevel.resourcereadfailureblocker`) is detected at startup: only the integrated failure handling is disabled for the session and the standalone DLL keeps owning it, while fast init and every other feature keep running. A native dialog shows the DLL path and asks the user to exit, uninstall and restart. Detection is load-order independent via a soft dependency; the legacy FastInit conflict still deactivates the whole plugin.

## Deutsch

- Sets erscheinen einzeln in „More Levels“, sobald ihr jeweiliger Konvertierungs- und Katalogisierungsvorgang fertig ist. Menü „loading x/y“, Eckanzeige für Dateien bzw. Sets. Sets werden nacheinander verarbeitet; Erstkonvertierung eventuell etwas länger, weitere Starts unverändert.
- Erkennt die eigenständige ResourceReadFailureBlocker-DLL. Bei Konflikt wird nur die integrierte Fehlerbehandlung deaktiviert; die übrigen Funktionen bleiben aktiv. Der Dialog zeigt den DLL-Pfad: Spiel beenden, eigenständige DLL entfernen und neu starten. Der Konflikt mit einem alten FastInit deaktiviert weiterhin das gesamte Plugin.

## Français

- Les ensembles apparaissent progressivement dans « More Levels » dès leur conversion et catalogage terminés. Le menu affiche « loading x/y », l'indicateur les fichiers puis les ensembles. Traitement séquentiel par ensemble : première conversion éventuellement plus longue, démarrages suivants inchangés.
- Détecte la DLL ResourceReadFailureBlocker autonome. Seule la gestion intégrée des erreurs est désactivée ; le reste fonctionne. La boîte de dialogue indique son chemin : quitter le jeu, retirer la DLL autonome et redémarrer. Un ancien FastInit désactive toujours tout le plugin.

## Italiano

- I gruppi appaiono progressivamente in «More Levels» appena conversione e catalogazione sono pronte. Menu «loading x/y», indicatore di file e gruppi. Elaborazione sequenziale per gruppo: prima conversione forse più lunga, avvii successivi invariati.
- Rileva la DLL autonoma ResourceReadFailureBlocker, disabilitando solo la gestione errori integrata; il resto funziona. Il dialogo mostra il percorso: uscire, rimuovere la DLL autonoma e riavviare. Un FastInit vecchio continua a disabilitare l'intero plugin.

## 한국어

- 세트별 변환과 카탈로그 생성이 완료되는 즉시 «More Levels»에 표시합니다. 메뉴에 «loading x/y», 우측 상단에 파일/세트 진행률을 표시합니다. 세트별 순차 처리로 첫 변환은 약간 길어질 수 있으며 이후 시작은 동일합니다.
- 독립 ResourceReadFailureBlocker DLL을 감지하면 통합 오류 처리만 끄고 나머지 기능은 유지합니다. 팝업에 DLL 경로를 표시하며 게임 종료 후 해당 DLL 제거 및 재시작을 안내합니다. 기존 FastInit 충돌 시에는 여전히 전체 플러그인이 비활성화됩니다.

## Español (España)

- Los conjuntos aparecen progresivamente en «More Levels» al terminar su conversión y catalogación. El menú muestra «loading x/y» y el indicador, archivos y conjuntos. Procesamiento secuencial por conjunto: primera conversión quizás más lenta; arranques posteriores sin cambios.
- Detecta la DLL independiente ResourceReadFailureBlocker y solo desactiva la gestión integrada de errores; el resto funciona. El aviso muestra su ruta: salir del juego, retirar la DLL independiente y reiniciar. Un FastInit antiguo sigue desactivando todo el complemento.

## 简体中文

启动准备与"更多关卡"菜单并行显示，并检测未卸载的独立版「选档空白修复」补丁。

- 每个关卡集的启动转换（`DIY info checking`）与编目按集合流水线执行：一个集合转换完、编目完就立即出现在"更多关卡"菜单，菜单头部显示"加载中 x/y"，不再等全部集合准备完一次性显示。右上角角标在转换期显示文件进度、编目期显示集合进度。
- 转换与编目按集合严格串行（该集合 worker 全部退出、工作目录清理完才发起编目请求），不引入新的并发；转换批次之间的进图/预览门禁保持原逻辑。首次转换的启动总时长可能略增（失去跨集合转换并行），已转换过的启动不受影响。
- 启动时检测仍安装的独立版 ResourceReadFailureBlocker DLL（GUID `com.ch3ngyz.plugin.overcooked2.diylevel.resourcereadfailureblocker`）：本次启动仅停用集成的失败拦截功能，由已安装的独立版继续负责，快速载入等其余功能照常运行。游戏原生弹窗显示独立版 DLL 路径，提示退出游戏、卸载后重启。软依赖保证检测不受加载顺序影响；旧版 FastInit 的冲突仍为整包停用。

## 繁體中文

- 啟動轉換（`DIY info checking`）及編目依關卡集串行處理，完成一集即出現在「更多關卡」，選單顯示「載入中 x/y」，右上角顯示檔案／集合進度。首次轉換可能略久，已轉換的啟動不受影響。
- 偵測獨立版 ResourceReadFailureBlocker DLL（GUID `com.ch3ngyz.plugin.overcooked2.diylevel.resourcereadfailureblocker`），僅停用整合的失敗攔截，其餘功能正常。原生視窗顯示 DLL 路徑，提示離開遊戲、卸載獨立版後重新啟動。舊版 FastInit 衝突仍會停用整個外掛。

## Русский

- Наборы появляются в «More Levels» по мере завершения своей конвертации и каталогизации. Меню показывает «loading x/y», индикатор — файлы и наборы. Обработка последовательная; первое преобразование может быть дольше, последующие запуски без изменений.
- Обнаруживает отдельную DLL ResourceReadFailureBlocker и отключает только встроенную обработку ошибок; остальное работает. Диалог показывает путь: выйти, удалить отдельную DLL и перезапустить. Старый FastInit по-прежнему отключает весь плагин.

## 日本語

- 各セットの変換とカタログ作成が完了するたびに「More Levels」に表示します。メニューに「loading x/y」、右上にファイル・セット進捗を表示。セット単位の直列処理のため初回変換は少し長くなる場合がありますが、以降は影響なし。
- 単体版 ResourceReadFailureBlocker DLL を検出し、統合エラー処理のみ無効化します。その他の機能は継続。ダイアログにパスを表示するので、ゲーム終了後に単体 DLL を削除し再起動してください。旧 FastInit と競合する場合は従来通り全プラグインを無効化します。

## Polski

- Zestawy pojawiają się stopniowo w „More Levels” po własnej konwersji i katalogowaniu. Menu pokazuje „loading x/y”, wskaźnik pliki i zestawy. Przetwarzanie kolejno per zestaw; pierwsza konwersja może potrwać dłużej, kolejne starty bez zmian.
- Wykrywa samodzielną DLL ResourceReadFailureBlocker i wyłącza tylko zintegrowaną obsługę błędów; reszta działa. Okno podaje ścieżkę: wyjdź z gry, usuń osobną DLL i uruchom ponownie. Stary FastInit nadal wyłącza całą wtyczkę.

## Português (Brasil)

- Conjuntos aparecem progressivamente em “More Levels” ao terminar sua conversão e catalogação. Menu “loading x/y”, indicador de arquivos e conjuntos. Processamento sequencial por conjunto; a primeira conversão pode demorar mais, as seguintes não mudam.
- Detecta a DLL independente ResourceReadFailureBlocker e desativa apenas o tratamento integrado de falhas; o restante funciona. A caixa mostra o caminho: saia do jogo, remova a DLL independente e reinicie. FastInit antigo ainda desativa o plugin inteiro.

# 1.9.4

## English

Fixes a hang on the save selection screen after upgrading to OC2DIYLevel 0.11.1.

- Adapts to the new level configuration API and initializes the templates for standard and Horde levels.
- The same DLL supports OC2DIYLevel 0.10.0, 0.11.0, and 0.11.1.

## Deutsch

Behebt das Hängen der Speicherauswahl nach dem Update auf OC2DIYLevel 0.11.1. Passt die Konfigurations-API für normale und Horde-Level an. Eine DLL für 0.10.0, 0.11.0 und 0.11.1.

## Français

Corrige le blocage de la sélection de sauvegarde avec OC2DIYLevel 0.11.1. Adapte l'API de configuration et les modèles des niveaux standard et Horde. Une DLL pour 0.10.0, 0.11.0 et 0.11.1.

## Italiano

Corregge il blocco alla selezione del salvataggio con OC2DIYLevel 0.11.1. Adatta l'API di configurazione e i modelli dei livelli normali e Orda. Una DLL per 0.10.0, 0.11.0 e 0.11.1.

## 한국어

OC2DIYLevel 0.11.1 업데이트 후 저장 슬롯 확인 화면에서 멈추는 문제를 수정합니다. 새 레벨 구성 API와 일반/호드 템플릿을 지원합니다. 동일 DLL로 0.10.0, 0.11.0, 0.11.1을 지원합니다.

## Español (España)

Corrige el bloqueo al confirmar una partida guardada con OC2DIYLevel 0.11.1. Adapta la API y las plantillas de niveles normales y de Horda. Una DLL para 0.10.0, 0.11.0 y 0.11.1.

## 简体中文

修复升级到 OC2DIYLevel 0.11.1 后，确认存档时卡在选档界面的问题。

- 适配新版关卡配置接口，初始化普通关卡和持久战所需的配置模板。
- 同一份 DLL 兼容 OC2DIYLevel 0.10.0、0.11.0 和 0.11.1。

## 繁體中文

修正升級至 OC2DIYLevel 0.11.1 後確認存檔時卡在選檔畫面的問題。適配新版關卡設定介面及一般關卡、持久戰樣板。同一 DLL 相容 0.10.0、0.11.0、0.11.1。

## Русский

Исправлено зависание выбора сохранения с OC2DIYLevel 0.11.1. Адаптирован API конфигурации и шаблоны обычных уровней и орды. Одна DLL для 0.10.0, 0.11.0 и 0.11.1.

## 日本語

OC2DIYLevel 0.11.1 への更新後にセーブ選択が固まる問題を修正。新しい設定 API と通常・ホードステージのテンプレートに対応し、1つの DLL が 0.10.0、0.11.0、0.11.1 をサポートします。

## Polski

Naprawiono zawieszanie wyboru zapisu po aktualizacji do OC2DIYLevel 0.11.1. Dostosowano API konfiguracji i szablony poziomów zwykłych i hordy. Jeden DLL dla 0.10.0, 0.11.0 i 0.11.1.

## Português (Brasil)

Corrige o travamento na seleção de save com OC2DIYLevel 0.11.1. Adapta a API e os modelos das fases normais e de Horda. Uma DLL para 0.10.0, 0.11.0 e 0.11.1.

# 1.9.3

## English

Detects legacy DIYLevel FastInit installations to prevent duplicate hooks from versions using different GUIDs.

- Checks the legacy GUID `yang.oc2.diylevel.fastinit` at startup and disables the new version's hooks when found.
- Shows the old DLL's full path in a native game dialog, asking the player to exit, uninstall that DLL and restart.

## Deutsch

Erkennt die alte FastInit-GUID `yang.oc2.diylevel.fastinit` und deaktiviert bei Konflikt die neuen Hooks. Der Spieldialog zeigt den vollständigen DLL-Pfad: Spiel beenden, alte DLL deinstallieren, neu starten.

## Français

Détecte l'ancien GUID FastInit `yang.oc2.diylevel.fastinit` et désactive les nouveaux hooks en cas de conflit. Le dialogue affiche le chemin complet : quitter le jeu, désinstaller l'ancienne DLL et redémarrer.

## Italiano

Rileva il vecchio GUID FastInit `yang.oc2.diylevel.fastinit` e disattiva i nuovi hook in caso di conflitto. Il dialogo mostra il percorso completo: uscire dal gioco, disinstallare la vecchia DLL e riavviare.

## 한국어

기존 FastInit GUID `yang.oc2.diylevel.fastinit`를 감지해 충돌 시 새 버전을 비활성화합니다. 팝업에 기존 DLL 전체 경로를 표시합니다. 게임 종료 후 이전 DLL을 제거하고 재시작하세요.

## Español (España)

Detecta el GUID antiguo `yang.oc2.diylevel.fastinit` y desactiva los nuevos hooks si hay conflicto. El aviso muestra la ruta completa: sal del juego, desinstala la DLL antigua y reinicia.

## 简体中文

新增旧版 DIYLevel 快速载入（启动速度优化）检测，避免更换 GUID 前后的版本同时安装补丁。

- 启动时检测旧 GUID `yang.oc2.diylevel.fastinit`，检测到后停用新版补丁。
- 复用游戏原生弹窗，显示旧版 DLL 完整路径，提示退出游戏、卸载旧版后重启。

## 繁體中文

偵測舊版 FastInit GUID `yang.oc2.diylevel.fastinit`，發現衝突時停用新版補丁。原生視窗顯示舊 DLL 完整路徑：請離開遊戲、卸載舊版後重新啟動。

## Русский

Обнаруживает старый GUID `yang.oc2.diylevel.fastinit` и отключает новые хуки при конфликте. Диалог показывает полный путь: выйдите из игры, удалите старую DLL и перезапустите.

## 日本語

旧 FastInit の GUID `yang.oc2.diylevel.fastinit` を検出し、競合時に新版フックを無効化します。ダイアログに完全なパスを表示します。ゲームを終了し旧 DLL を削除後、再起動してください。

## Polski

Wykrywa stary GUID FastInit `yang.oc2.diylevel.fastinit` i przy konflikcie wyłącza nowe hooki. Okno pokazuje pełną ścieżkę: wyjdź z gry, odinstaluj starą DLL i uruchom ponownie.

## Português (Brasil)

Detecta o GUID antigo `yang.oc2.diylevel.fastinit` e desativa os novos hooks em caso de conflito. A caixa mostra o caminho completo: saia do jogo, desinstale a DLL antiga e reinicie.

# 1.9.2

## English

Corrects large dirty-stack washing counts and whole-stack destruction. Only the host needs the update.

- Fixes clients stopping washing early above 15 plates, such as a sink with 20 dirty plates yielding only four clean plates. The host retains the actual count, advertises at most 15 in add/cleaned events, and reports zero only when all plates are washed.
- Uses the original single-entity destruction message for whole dirty stacks, destroying child plates with their root and avoiding the recursive message's fixed descendant array.
- Preserves the original wire format and client decoding, so guests do not need to update FastInit. Other object destruction and existing loading features are unchanged.

**Requirements and installation:** Overcooked! 2, BepInEx 5 and OC2DIYLevel 0.10.0 or 0.11.0. Close the game and replace `BepInEx/plugins/DIYLevelFastInit.dll`. Keep any map-specific runtime libraries required by their authors. If the standalone ResourceReadFailureBlocker is installed, move its DLL outside the entire `BepInEx/plugins/` scan tree.

## Deutsch

Nur der Host muss aktualisieren. Behebt vorzeitiges Ende des Spülens bei über 15 Tellern (z. B. 20 ergeben nur 4). Host behält echte Anzahl und meldet höchstens 15, null erst nach vollständigem Spülen. Ganze Schmutztellerstapel werden samt Kindobjekten per Original-Einzelobjektnachricht entfernt. Netzwerkformat und andere Objekte bleiben unverändert; Gäste brauchen kein Update.

**Installation:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 oder 0.11.0. Spiel beenden und `BepInEx/plugins/DIYLevelFastInit.dll` ersetzen. Kartenspezifische Laufzeitbibliotheken gemäß Anleitung installieren. Eigenständige ResourceReadFailureBlocker-DLL aus dem gesamten `BepInEx/plugins/`-Baum entfernen.

## Français

Seul l'hôte doit mettre à jour. Corrige l'arrêt du lavage au-delà de 15 assiettes (p. ex. 20 n'en donnent que 4). L'hôte conserve le nombre réel, envoie au plus 15 et zéro uniquement à la fin. Les piles sales entières sont détruites avec leurs enfants via le message original d'objet unique. Format réseau et autres objets inchangés ; les invités n'ont pas à mettre à jour.

**Installation :** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 ou 0.11.0. Fermer le jeu et remplacer `BepInEx/plugins/DIYLevelFastInit.dll`. Installer les bibliothèques propres aux cartes selon leurs instructions. Retirer la DLL ResourceReadFailureBlocker autonome de toute l'arborescence `BepInEx/plugins/`.

## Italiano

Solo l'host deve aggiornare. Corregge l'interruzione del lavaggio oltre 15 piatti (ad es. da 20 se ne ottengono solo 4). L'host mantiene il numero effettivo, comunica al massimo 15 e zero solo a lavaggio ultimato. Le pile sporche vengono distrutte con i figli tramite il messaggio originale a singolo oggetto. Formato di rete e altri oggetti invariati; gli ospiti non devono aggiornare.

**Installazione:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 o 0.11.0. Chiudere il gioco e sostituire `BepInEx/plugins/DIYLevelFastInit.dll`. Installare i runtime richiesti dalle mappe. Rimuovere la DLL ResourceReadFailureBlocker autonoma dall'intero albero `BepInEx/plugins/`.

## 한국어

호스트만 업데이트하면 됩니다. 접시가 15개를 초과하면 세척이 조기 종료되는 문제(20개 중 4개만 세척 등)를 수정합니다. 호스트는 실제 수량을 유지하고 최대 15를 전송하며 모두 씻은 후 0을 전송합니다. 더러운 접시 더미를 기존 단일 객체 메시지로 하위 접시까지 제거합니다. 통신 형식과 다른 객체는 변경되지 않으며 게스트는 업데이트할 필요가 없습니다.

**설치:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 또는 0.11.0. 게임 종료 후 `BepInEx/plugins/DIYLevelFastInit.dll`을 교체하세요. 맵별 런타임은 맵 설명에 따라 설치하고 독립 ResourceReadFailureBlocker DLL은 전체 `BepInEx/plugins/` 트리 밖으로 이동하세요.

## Español (España)

Solo el anfitrión debe actualizar. Corrige que el lavado termine antes de tiempo con más de 15 platos (p. ej., 20 dan solo 4 limpios). El anfitrión conserva la cantidad real, comunica hasta 15 y cero al acabar. Las pilas sucias se destruyen con sus platos hijos mediante el mensaje original de objeto único. Formato de red y otros objetos sin cambios; los invitados no necesitan actualizar.

**Instalación:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 o 0.11.0. Cierra el juego y sustituye `BepInEx/plugins/DIYLevelFastInit.dll`. Instala las bibliotecas requeridas por cada mapa y retira la DLL independiente ResourceReadFailureBlocker de todo el árbol `BepInEx/plugins/`.

## 简体中文

修正大量脏盘的洗碗计数与整摞销毁流程，只需房主更新。

- 修复洗碗池超过 15 个脏盘时客户端提前停止的问题，例如放入 20 个后只洗出 4 个。房主保留真实数量，加入／洗完事件发送最多 15 的兼容数量，全部洗完才通知客户端归零。
- 整摞脏盘改用原版单对象销毁消息，客户端连同子盘子一起销毁，避开递归销毁消息固定子实体数组的限制。
- 保持原版消息格式与客户端解码兼容，队友无需更新 FastInit。其他物品的销毁和原有加载功能保持不变。

**要求与安装：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 或 0.11.0。关闭游戏后替换 `BepInEx/plugins/DIYLevelFastInit.dll`。地图专用运行库仍按地图说明安装。已安装独立 ResourceReadFailureBlocker 的，请将其 DLL 移出整个 `BepInEx/plugins/` 扫描目录。

## 繁體中文

修正大量髒盤的洗碗計數與整疊銷毀流程，只需房主更新。
- 修正超過 15 個髒盤時客機提早停止洗碗（如 20 個只洗出 4 個）。房主保留實際數量，事件最多傳送 15，全部洗完才傳送零。
- 整疊髒盤使用原版單物件銷毀訊息，客機連同子盤一併銷毀，避開遞迴訊息的固定陣列限制。原版通訊格式、其他物件及載入功能維持不變，隊友無須更新。

**需求與安裝：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 或 0.11.0。關閉遊戲後替換 `BepInEx/plugins/DIYLevelFastInit.dll`。地圖專用執行庫仍依地圖說明安裝。若已安裝獨立 ResourceReadFailureBlocker，將其 DLL 移出整個 `BepInEx/plugins/` 掃描目錄。

## Русский

Обновление нужно только хосту. Исправлено преждевременное завершение мытья более 15 тарелок (например, из 20 лишь 4 чистые). Хост сохраняет реальное число, передаёт максимум 15 и ноль лишь после завершения. Стопки грязных тарелок уничтожаются с дочерними объектами исходным сообщением об одном объекте. Сетевой формат и другие объекты не изменены; гостям обновление не нужно.

**Установка:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 или 0.11.0. Закройте игру и замените `BepInEx/plugins/DIYLevelFastInit.dll`. Установите библиотеки по инструкциям карт. Уберите отдельную DLL ResourceReadFailureBlocker за пределы всего дерева `BepInEx/plugins/`.

## 日本語

ホストのみ更新が必要です。15枚を超える皿洗いが途中で止まる問題（20枚中4枚しか洗えないなど）を修正。ホストは実数を保持し、最大15を送信、全皿完了時のみ0を送ります。汚れた皿の山は従来の単一オブジェクト破棄メッセージで子皿ごと破棄します。通信形式と他オブジェクトは変更せず、ゲストの更新は不要です。

**要件・導入：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 または 0.11.0。ゲームを終了し `BepInEx/plugins/DIYLevelFastInit.dll` を置換。マップ固有ランタイムは各説明に従い、単体版 ResourceReadFailureBlocker DLL は `BepInEx/plugins/` ツリー全体の外へ移動してください。

## Polski

Aktualizuje tylko host. Naprawiono przedwczesne zakończenie mycia ponad 15 talerzy (np. z 20 tylko 4 czyste). Host zachowuje rzeczywistą liczbę, wysyła najwyżej 15 i zero dopiero po umyciu całości. Stosy brudnych talerzy są niszczone wraz z dziećmi oryginalnym komunikatem pojedynczego obiektu. Format sieci i inne obiekty bez zmian; goście nie muszą aktualizować.

**Instalacja:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 lub 0.11.0. Zamknij grę i zastąp `BepInEx/plugins/DIYLevelFastInit.dll`. Zainstaluj biblioteki wymagane przez mapy; przenieś samodzielną DLL ResourceReadFailureBlocker poza całe drzewo `BepInEx/plugins/`.

## Português (Brasil)

Só o anfitrião precisa atualizar. Corrige a lavagem interrompida acima de 15 pratos (por exemplo, 20 rendiam só 4 limpos). O anfitrião mantém a contagem real, envia no máximo 15 e zero apenas ao concluir. Pilhas sujas inteiras são destruídas com os pratos filhos pela mensagem original de objeto único. Formato de rede e outros objetos inalterados; convidados não precisam atualizar.

**Instalação:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 ou 0.11.0. Feche o jogo e substitua `BepInEx/plugins/DIYLevelFastInit.dll`. Instale bibliotecas exigidas pelos mapas. Mova a DLL independente ResourceReadFailureBlocker para fora de toda a árvore `BepInEx/plugins/`.

# 1.9.1

## English

Automatically refreshes the level catalog, expands LZ4HC conversion and integrates resource-load failure notices.

- Checks level directories in the background roughly every five seconds, refreshing the catalog and converting added or changed bundles when needed. Refresh progress appears only for additions, deletions or renames. Changes wait during gameplay, transitions and save selection.
- Converts compatible bundles such as `info_*` and `s_*` to LZ4HC. Ordinary LZ4 bundles from older versions can also be converted; existing HC bundles are skipped.
- Supports parallel files and block encoding within a file, scheduled against an estimated memory budget. `Loading.ConversionMemoryBudgetMiB` defaults to 800 MiB and is configurable; it controls conversion tasks, not total game memory.
- Replaces source files after validation and deletes their original backups and restoration records. Removes `.diylevel-fastinit` after all tasks finish when it contains only unused empty lock files. **New conversions do not retain restorable originals.**
- Integrates the ResourceReadFailureBlocker source, supporting DIYLevel 0.10 and 0.11. Failures that prevent configuration building or resource preparation show the level, resource and error details while preserving the original exception logs.
- Fixes missing notices on repeated failed attempts, inaccurate exception text and runtime helper exceptions being treated as fatal level-load failures.

**Requirements:** Overcooked! 2, BepInEx 5, and OC2DIYLevel 0.10.0 or 0.11.0. Maps with dedicated runtime library requirements still need them installed per the map's instructions.

**Install:** Close the game and replace the existing FastInit DLL in `BepInEx/plugins/`. If the standalone ResourceReadFailureBlocker is installed, move its DLL outside the entire `BepInEx/plugins/` directory, including copies in subdirectories.

**First startup:** Resource conversion still takes time and temporarily requires additional disk space.

## Deutsch

- Automatische Katalogaktualisierung ca. alle 5 s im Hintergrund, einschließlich Konvertierung neuer/geänderter Pakete; Fortschritt nur bei Hinzufügen, Löschen oder Umbenennen. Im Spiel, bei Übergängen und Speicherauswahl wird gewartet.
- Kompatible `info_*`, `s_*` und ältere LZ4-Pakete werden zu LZ4HC konvertiert, bestehende HC-Pakete übersprungen. Parallele Dateien und Blöcke; `Loading.ConversionMemoryBudgetMiB` (800 MiB) begrenzt geschätzte Konvertierungsaufgaben, nicht den gesamten Spielspeicher.
- Nach erfolgreicher Prüfung werden Originale ersetzt und Sicherungen/Wiederherstellungsdaten gelöscht. Leere unbenutzte Sperrdateien in `.diylevel-fastinit` werden bereinigt. **Neue Konvertierungen behalten keine wiederherstellbaren Originale.**
- Integriert ResourceReadFailureBlocker für DIYLevel 0.10/0.11: Fehlerdialog mit Level, Ressource und Ursache; Originalprotokolle bleiben. Behebt fehlende Wiederholungswarnungen, ungenaue Fehlertexte und falsche fatale Meldungen bei Hilfsfehlern.

**Anforderungen/Installation:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 oder 0.11.0; kartenspezifische Laufzeitbibliotheken gemäß Anleitung. Spiel schließen, FastInit-DLL in `BepInEx/plugins/` ersetzen und eigenständige ResourceReadFailureBlocker-DLL samt Unterordnerkopien aus dem gesamten Baum entfernen. Erster Start benötigt Zeit und vorübergehend mehr Speicherplatz.

## Français

- Actualisation automatique du catalogue toutes les 5 s environ en arrière-plan, conversion des packs nouveaux/modifiés ; progression uniquement pour ajout, suppression ou renommage. Différée en jeu, transition ou sélection de sauvegarde.
- Les packs compatibles `info_*`, `s_*` et anciens LZ4 passent en LZ4HC ; les HC existants sont ignorés. Fichiers et blocs traités en parallèle ; `Loading.ConversionMemoryBudgetMiB` (800 Mio) limite l'estimation des conversions, pas la mémoire totale du jeu.
- Après vérification, remplacement des originaux et suppression des sauvegardes/données de restauration. Nettoyage des verrous vides inutilisés dans `.diylevel-fastinit`. **Les nouvelles conversions ne conservent pas d'originaux restaurables.**
- Intègre ResourceReadFailureBlocker pour DIYLevel 0.10/0.11 : dialogue avec niveau, ressource et cause, journaux originaux conservés. Corrige les alertes répétées manquantes, les textes imprécis et les erreurs auxiliaires signalées à tort comme fatales.

**Configuration/installation :** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 ou 0.11.0 ; installer les bibliothèques propres aux cartes. Fermer le jeu, remplacer FastInit dans `BepInEx/plugins/` et retirer la DLL ResourceReadFailureBlocker autonome de toute l'arborescence, sous-dossiers inclus. Premier démarrage plus long, avec espace disque temporaire supplémentaire.

## Italiano

- Aggiorna automaticamente il catalogo ogni 5 s circa in background, convertendo pacchetti nuovi/modificati; progresso solo per aggiunte, rimozioni o rinominazioni. Attende durante gioco, transizioni e scelta del salvataggio.
- Converte `info_*`, `s_*` e vecchi LZ4 compatibili in LZ4HC; salta gli HC esistenti. File e blocchi in parallelo; `Loading.ConversionMemoryBudgetMiB` (800 MiB) limita la stima delle conversioni, non la memoria totale del gioco.
- Dopo verifica sostituisce gli originali e cancella backup/dati di ripristino. Pulisce i lock vuoti inutilizzati in `.diylevel-fastinit`. **Le nuove conversioni non mantengono originali ripristinabili.**
- Integra ResourceReadFailureBlocker per DIYLevel 0.10/0.11: dialogo con livello, risorsa e causa, log originali preservati. Risolve avvisi mancanti su tentativi ripetuti, testi imprecisi e errori ausiliari erroneamente fatali.

**Requisiti/installazione:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 o 0.11.0; runtime delle mappe secondo istruzioni. Chiudere il gioco, sostituire FastInit in `BepInEx/plugins/`, rimuovere ResourceReadFailureBlocker autonoma da tutto l'albero, sottocartelle incluse. Il primo avvio richiede tempo e spazio disco temporaneo aggiuntivo.

## 한국어

- 약 5초마다 백그라운드에서 카탈로그를 자동 갱신하고 추가/변경 번들을 변환합니다. 추가, 삭제, 이름 변경 시에만 진행률을 표시하며 게임 중, 전환 및 저장 선택 중에는 연기합니다.
- 지원되는 `info_*`, `s_*`와 이전 LZ4를 LZ4HC로 변환하고 기존 HC는 건너뜁니다. 파일 및 블록 병렬 처리, `Loading.ConversionMemoryBudgetMiB`(800 MiB)는 변환 작업의 추정 예산이며 전체 게임 메모리 제한이 아닙니다.
- 검증 후 원본을 교체하고 백업 및 복원 기록을 삭제합니다. `.diylevel-fastinit`의 미사용 빈 잠금 파일을 정리합니다. **새 변환은 복원할 원본을 보존하지 않습니다.**
- DIYLevel 0.10/0.11용 ResourceReadFailureBlocker 통합: 레벨, 리소스, 원인 팝업 및 원본 로그 유지. 반복 오류 알림 누락, 부정확한 오류 문구 및 보조 작업의 오류를 치명적 실패로 오인하는 문제를 수정합니다.

**요건/설치:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 또는 0.11.0, 맵별 런타임은 지침에 따라 설치하세요. 게임을 종료하고 `BepInEx/plugins/`의 FastInit DLL을 교체하며 독립 ResourceReadFailureBlocker DLL과 하위 폴더 복사본을 전체 트리 밖으로 이동하세요. 첫 실행에는 시간과 임시 디스크 공간이 필요합니다.

## Español (España)

- Actualiza automáticamente el catálogo cada 5 s aproximadamente en segundo plano y convierte paquetes nuevos o modificados. Progreso solo al añadir, borrar o renombrar; se aplaza durante partidas, transiciones y selección de guardado.
- Convierte `info_*`, `s_*` y LZ4 antiguos compatibles a LZ4HC; omite HC existentes. Archivos y bloques en paralelo; `Loading.ConversionMemoryBudgetMiB` (800 MiB) controla la estimación de conversiones, no la memoria total del juego.
- Tras verificar, sustituye originales y elimina copias y registros de restauración. Limpia bloqueos vacíos sin uso de `.diylevel-fastinit`. **Las conversiones nuevas no conservan originales restaurables.**
- Integra ResourceReadFailureBlocker para DIYLevel 0.10/0.11: diálogo con nivel, recurso y causa; conserva registros originales. Corrige avisos ausentes en fallos repetidos, textos imprecisos y errores auxiliares considerados fatales por equivocación.

**Requisitos/instalación:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 o 0.11.0; instala bibliotecas específicas de los mapas. Cierra el juego, sustituye FastInit en `BepInEx/plugins/` y retira ResourceReadFailureBlocker independiente de todo el árbol, incluidas subcarpetas. El primer inicio requiere tiempo y espacio adicional temporal.

## 简体中文

自动刷新关卡目录，扩展 LZ4HC 转换，并整合资源加载失败提示。

- 后台约每 5 秒检查关卡目录，发现变化后自动刷新并转换新增或变化的资源包；只有新增、删除或重命名时显示右上角刷新进度。游戏中、切图或选档期间延后处理。
- 将 `info_*`、`s_*`等兼容资源包统一转为 LZ4HC；旧版普通 LZ4 包也可转换，已有 HC 包直接跳过。
- 支持多文件及文件内分块并行，按估算内存预算调度。`Loading.ConversionMemoryBudgetMiB` 默认 800 MiB，可配置；该预算用于转换任务，不是游戏总内存的硬限制。
- 转换校验成功后替换原文件，删除原件备份与恢复记录；全部任务完成后清理仅剩空闲空锁文件的 `.diylevel-fastinit` 目录。**新转换完成后不保留可供恢复的原件。**
- 融合 ResourceReadFailureBlocker 源码，兼容 DIYLevel 0.10 和 0.11。真正导致配置构建或资源准备失败时弹窗提示关卡、资源和错误原因，保留原始异常日志。
- 修复同一关卡再次失败不再提示、错误类型显示不准确，以及把运行期辅助初始化异常直接判为关卡加载失败的问题。

**运行要求：** Overcooked! 2、BepInEx 5，以及 OC2DIYLevel 0.10.0 或 0.11.0。地图另有专用运行库要求时，仍需按地图说明安装。

**安装方式：** 关闭游戏，替换 `BepInEx/plugins/` 中已有的 FastInit DLL。已安装独立 ResourceReadFailureBlocker 的，请将其 DLL 移出整个 `BepInEx/plugins/` 目录，包括子目录中的副本。

**首次启动：** 资源转换仍需等待，过程中会临时占用额外磁盘空间。

## 繁體中文

- 背景約每 5 秒自動重新整理關卡目錄，轉換新增或變更套件；僅新增、刪除或重新命名時顯示進度。遊戲中、切換場景和選檔時延後。
- 將相容 `info_*`、`s_*`、舊版 LZ4 統一轉成 LZ4HC，已有 HC 略過。多檔案／區塊平行，`Loading.ConversionMemoryBudgetMiB` 預設 800 MiB，為轉換估算預算而非遊戲總記憶體硬限制。
- 驗證成功後替換原檔並刪除備份與恢復紀錄，完成時清理只有未使用空鎖檔的 `.diylevel-fastinit`。**新轉換不保留可恢復原件。**
- 整合 ResourceReadFailureBlocker，支援 DIYLevel 0.10/0.11；真正資源或設定失敗時顯示關卡、資源和原因，保留原始日誌。修正重複失敗未提示、不準確錯誤文字與輔助初始化誤判為致命載入失敗。

**需求與安裝：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 或 0.11.0，地圖專用執行庫依地圖說明安裝。離開遊戲，替換 `BepInEx/plugins/` 中 FastInit DLL，將獨立 ResourceReadFailureBlocker DLL（含子目錄副本）移出整個掃描目錄。首次啟動需等待並暫時占用額外磁碟空間。

## Русский

- Автообновление каталога примерно каждые 5 с в фоне, конвертация новых/изменённых пакетов. Прогресс только при добавлении, удалении или переименовании; в игре, переходах и выборе сохранения отложено.
- Совместимые `info_*`, `s_*` и старые LZ4 преобразуются в LZ4HC, готовые HC пропускаются. Параллельные файлы и блоки; `Loading.ConversionMemoryBudgetMiB` (800 МиБ) ограничивает оценку задач преобразования, а не память игры.
- После проверки оригиналы заменяются, резервные копии и записи восстановления удаляются. Очищаются пустые неиспользуемые блокировки `.diylevel-fastinit`. **Новые преобразования не оставляют восстанавливаемых оригиналов.**
- Интегрирован ResourceReadFailureBlocker для DIYLevel 0.10/0.11: окно с уровнем, ресурсом и причиной, сохранение исходных логов. Исправлены пропуски повторных уведомлений, неточный текст и ложные фатальные ошибки вспомогательных процедур.

**Требования/установка:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 или 0.11.0; дополнительные библиотеки по инструкциям карт. Закройте игру, замените FastInit в `BepInEx/plugins/`, уберите отдельную DLL ResourceReadFailureBlocker из всего дерева, включая подпапки. Первый запуск требует времени и временного дополнительного места.

## 日本語

- 約5秒ごとにバックグラウンドでカタログを自動更新し、追加・変更バンドルを変換。進捗表示は追加・削除・改名時のみ。プレイ中、場面切替、セーブ選択中は延期します。
- 対応する `info_*`、`s_*`、旧 LZ4 を LZ4HC に変換し、既存 HC はスキップ。ファイルとブロックを並列処理し、`Loading.ConversionMemoryBudgetMiB`（既定800 MiB）は変換の推定予算であり、ゲーム全体のメモリ上限ではありません。
- 検証後に元ファイルを置換し、バックアップと復元記録を削除。未使用の空ロックのみの `.diylevel-fastinit` を整理します。**新規変換では復元可能な元ファイルは残りません。**
- DIYLevel 0.10/0.11 対応の ResourceReadFailureBlocker を統合。ステージ、リソース、原因のエラー表示と元ログの保持。繰り返し失敗時の通知漏れ、不正確な文言、補助処理のエラーを致命的と誤判定する問題を修正。

**要件・導入：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 または 0.11.0。マップ固有ランタイムは各指示に従ってください。ゲーム終了後に `BepInEx/plugins/` の FastInit DLL を置換し、単体 ResourceReadFailureBlocker DLL をサブフォルダー含むツリー全体から移動。初回起動には時間と一時的な追加ディスク容量が必要です。

## Polski

- Automatyczne odświeżanie katalogu co ok. 5 s w tle, konwersja nowych/zmienionych pakietów. Postęp tylko przy dodaniu, usunięciu lub zmianie nazwy; odroczone podczas gry, przejść i wyboru zapisu.
- Zgodne `info_*`, `s_*` i stare LZ4 są konwertowane do LZ4HC; istniejące HC pomijane. Równoległe pliki i bloki; `Loading.ConversionMemoryBudgetMiB` (800 MiB) ogranicza szacowane zadania konwersji, nie całą pamięć gry.
- Po weryfikacji zastępuje oryginały i usuwa kopie oraz zapisy odzyskiwania. Czyści nieużywane puste blokady `.diylevel-fastinit`. **Nowe konwersje nie zachowują oryginałów do odzyskania.**
- Integruje ResourceReadFailureBlocker dla DIYLevel 0.10/0.11: okno z poziomem, zasobem i przyczyną, oryginalne logi zachowane. Naprawia brak powtórnych powiadomień, niedokładne teksty i błędnie krytyczne wyjątki pomocnicze.

**Wymagania/instalacja:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 lub 0.11.0; biblioteki map wg instrukcji. Zamknij grę, zastąp FastInit w `BepInEx/plugins/` i przenieś samodzielną DLL ResourceReadFailureBlocker poza całe drzewo, w tym podfolderów. Pierwszy start wymaga czasu i tymczasowego miejsca na dysku.

## Português (Brasil)

- Atualiza automaticamente o catálogo a cada 5 s aproximadamente em segundo plano e converte pacotes novos/alterados. Progresso só ao adicionar, excluir ou renomear; adiado durante jogo, transições e seleção de save.
- Converte `info_*`, `s_*` e LZ4 antigos compatíveis para LZ4HC; ignora HC existentes. Arquivos e blocos em paralelo; `Loading.ConversionMemoryBudgetMiB` (800 MiB) controla o orçamento estimado de conversão, não a memória total do jogo.
- Após validar, substitui originais e exclui backups e registros de restauração. Limpa travas vazias sem uso de `.diylevel-fastinit`. **Novas conversões não mantêm originais restauráveis.**
- Integra ResourceReadFailureBlocker para DIYLevel 0.10/0.11: diálogo com fase, recurso e causa, preservando logs originais. Corrige avisos ausentes em falhas repetidas, textos incorretos e erros auxiliares tratados como fatais.

**Requisitos/instalação:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 ou 0.11.0; bibliotecas por mapa conforme instruções. Feche o jogo, substitua FastInit em `BepInEx/plugins/` e mova a DLL independente ResourceReadFailureBlocker para fora de toda a árvore, incluindo subpastas. A primeira inicialização exige tempo e espaço temporário extra.

# 1.8.0

## English

Supports OC2DIYLevel 0.11 and speeds up startup and first-time catalog generation.

- One DLL now supports both OC2DIYLevel 0.10.0 and 0.11.0.
- Catalog generation parses serialized metadata directly instead of loading native info resources for uncached catalogs; offline comparison matched 8,791 scalar values across 24 real bundles and 193 levels against an independent extraction.
- Reduces per-frame waits while building the level catalog and logs per-stage startup timings, making it easy to distinguish catalog caching, common resources and thumbnail warmup.
- Localized plugin display name.
- First-startup info conversion and catalog generation still require waiting and extra disk space.

**Requirements:** Overcooked! 2, BepInEx 5, and OC2DIYLevel 0.10.0 or 0.11.0. Maps with dedicated runtime library requirements still need them installed per the map's instructions.

**Install:** Close the game and replace the existing FastInit DLL in `BepInEx/plugins/`.

## Deutsch

- Unterstützt OC2DIYLevel 0.10.0 und 0.11.0 mit einer DLL. Direkte Metadatenanalyse beschleunigt den Katalog ohne natives Laden uncachierter Info-Pakete; Offlinevergleich: 24 Pakete, 193 Level, 8.791 übereinstimmende Werte. Weniger Warteframes, Startzeiten je Phase im Log und lokalisierter Pluginname.
- Erster Start braucht weiterhin Zeit und zusätzlichen Speicherplatz für Konvertierung und Katalog.
**Anforderungen/Installation:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 oder 0.11.0, zusätzliche Kartenbibliotheken gemäß Anleitung. Spiel schließen und FastInit-DLL in `BepInEx/plugins/` ersetzen.

## Français

- Une DLL pour OC2DIYLevel 0.10.0 et 0.11.0. Analyse directe des métadonnées sans charger les packs info non mis en cache ; comparaison hors ligne : 24 packs, 193 niveaux, 8 791 valeurs identiques. Moins d'attentes par image, durée de chaque phase de démarrage consignée et nom du plugin localisé.
- Le premier démarrage nécessite toujours du temps et de l'espace disque supplémentaire.
**Configuration/installation :** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 ou 0.11.0, bibliothèques des cartes selon leurs instructions. Fermer le jeu et remplacer FastInit dans `BepInEx/plugins/`.

## Italiano

- Una DLL per OC2DIYLevel 0.10.0 e 0.11.0. Analisi diretta dei metadati senza caricare i pacchetti info privi di cache; confronto offline: 24 pacchetti, 193 livelli, 8.791 valori coincidenti. Meno attese per frame, log dei tempi per fase e nome plugin localizzato.
- Il primo avvio richiede ancora tempo e spazio disco aggiuntivo.
**Requisiti/installazione:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 o 0.11.0; runtime delle mappe secondo istruzioni. Chiudere il gioco e sostituire FastInit in `BepInEx/plugins/`.

## 한국어

- 하나의 DLL로 OC2DIYLevel 0.10.0과 0.11.0 지원. 캐시 없는 info 번들을 네이티브 로드하지 않고 메타데이터 직접 분석으로 카탈로그 생성 가속(오프라인 검증: 24개 번들, 193개 레벨, 8,791개 값 일치). 프레임 대기 감소, 시작 단계별 시간 로그와 플러그인 표시 이름 현지화.
- 첫 실행에는 변환 및 카탈로그 생성 시간과 추가 공간이 필요합니다.
**요건/설치:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 또는 0.11.0, 맵별 런타임은 지침에 따라 설치. 게임 종료 후 `BepInEx/plugins/`의 FastInit DLL 교체.

## Español (España)

- Una DLL para OC2DIYLevel 0.10.0 y 0.11.0. Análisis directo de metadatos sin cargar recursos info sin caché; comparación sin conexión: 24 paquetes, 193 niveles, 8.791 valores coincidentes. Menos esperas por fotograma, tiempos por etapa en el registro y nombre del complemento localizado.
- El primer inicio aún necesita tiempo y espacio adicional para conversión y catálogo.
**Requisitos/instalación:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 o 0.11.0; bibliotecas según cada mapa. Cierra el juego y sustituye FastInit en `BepInEx/plugins/`.

## 简体中文

兼容 OC2DIYLevel 0.11，并加快启动与首次索引生成。

- 同一个 DLL 兼容 OC2DIYLevel 0.10.0 与 0.11.0。
- 生成关卡目录改为直接解析序列化元数据，不再为未缓存的目录加载原生 info 资源；离线对比 24 个真实包、193 张关卡、8,791 项标量值，与独立提取结果一致。
- 减少构建关卡目录时的逐帧等待，并将启动各阶段耗时写入日志，便于区分目录缓存、公共资源与缩略图预热。
- 插件显示名本地化。
- 首次启动的 info 转换与目录生成仍需等待并占用额外磁盘空间。

**运行要求：** Overcooked! 2、BepInEx 5，以及 OC2DIYLevel 0.10.0 或 0.11.0。地图另有专用运行库要求时，仍需按地图说明安装。

**安装方式：** 关闭游戏，替换 `BepInEx/plugins/` 中已有的 FastInit DLL。

## 繁體中文

- 同一 DLL 相容 OC2DIYLevel 0.10.0、0.11.0。直接解析序列化中繼資料，不再載入未快取的原生 info 資源；離線比對 24 個套件、193 張關卡、8,791 項純量值皆一致。減少逐幀等待，記錄各啟動階段耗時，外掛顯示名稱本地化。
- 首次啟動的 info 轉換與目錄生成仍需等待與額外磁碟空間。
**需求與安裝：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 或 0.11.0，地圖專用執行庫依說明安裝。離開遊戲，替換 `BepInEx/plugins/` 中 FastInit DLL。

## Русский

- Одна DLL для OC2DIYLevel 0.10.0 и 0.11.0. Прямой разбор метаданных без нативной загрузки некэшированных info; офлайн-проверка: 24 пакета, 193 уровня, 8 791 совпавшее значение. Меньше ожиданий кадров, журнал времени этапов и локализованное имя плагина.
- Первый запуск всё ещё требует времени и дополнительного дискового пространства.
**Требования/установка:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 или 0.11.0, библиотеки карт по инструкциям. Закройте игру и замените FastInit в `BepInEx/plugins/`.

## 日本語

- 1つの DLL が OC2DIYLevel 0.10.0 と 0.11.0 に対応。未キャッシュの info をネイティブ読み込みせずメタデータを直接解析（オフライン比較で24バンドル、193ステージ、8,791値が一致）。フレーム待機を削減、起動段階別所要時間をログ出力、プラグイン名をローカライズ。
- 初回起動には変換・カタログ作成の時間と追加容量が必要。
**要件・導入：** Overcooked! 2、BepInEx 5、OC2DIYLevel 0.10.0 または 0.11.0、マップ固有ランタイムは各指示に従ってください。ゲーム終了後、`BepInEx/plugins/` の FastInit DLL を置換。

## Polski

- Jeden DLL obsługuje OC2DIYLevel 0.10.0 i 0.11.0. Bezpośrednia analiza metadanych bez natywnego ładowania niebuforowanych info; porównanie offline: 24 pakiety, 193 poziomy, 8791 zgodnych wartości. Mniej oczekiwań na klatki, czasy etapów w logu i zlokalizowana nazwa wtyczki.
- Pierwszy start nadal wymaga czasu i dodatkowego miejsca na dysku.
**Wymagania/instalacja:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 lub 0.11.0, biblioteki według instrukcji map. Zamknij grę i zastąp FastInit w `BepInEx/plugins/`.

## Português (Brasil)

- Uma DLL suporta OC2DIYLevel 0.10.0 e 0.11.0. Análise direta de metadados sem carregar nativamente info sem cache; comparação offline: 24 pacotes, 193 fases, 8.791 valores coincidentes. Menos esperas entre quadros, tempos por etapa no log e nome do plugin localizado.
- O primeiro início ainda exige tempo e espaço extra para conversão e catálogo.
**Requisitos/instalação:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 ou 0.11.0; bibliotecas dos mapas conforme instruções. Feche o jogo e substitua FastInit em `BepInEx/plugins/`.

# 1.7.0

## English

Improves DIY level loading while preserving the complete level catalog.

- Asynchronous resource preparation for single-player, hosts and clients.
- Loads the selected level’s resources when supported.
- Converts compatible `info*` bundles to LZ4 at startup, keeping their original paths.
- Keeps the save-selection dialog visible with input locked until the scene transition.
- Improves multiplayer loading handoff, cancellation and reconnection handling.
- Supports thumbnail prewarming when StageThumbnailPreview is installed.

**Requirements:** Overcooked! 2, BepInEx 5 and the complete OC2DIYLevel 0.10.0 package. Install any additional runtimes required by individual maps.

**Installation:** Close the game and replace the existing FastInit DLL in `BepInEx/plugins/`.

**First startup:** Conversion may take time and requires additional disk space. Original bundles and restoration records remain in each map’s `.diylevel-fastinit` folder. **Backups are retained after conversion and are not automatically cleaned on later startups.**

## Deutsch

- Asynchrone Ressourcenaufbereitung für Einzelspieler, Host und Gäste; lädt bei Unterstützung nur Ressourcen des ausgewählten Levels.
- Konvertiert kompatible `info*` beim Start zu LZ4 unter Beibehaltung des Pfads.
- Speicherauswahl bleibt nach Bestätigung sichtbar, Eingaben bis Szenenwechsel gesperrt. Verbesserte Multiplayer-Übergabe, Abbruch und Wiederverbindung. Vorschaubild-Vorladen mit StageThumbnailPreview.

**Anforderungen/Installation:** Overcooked! 2, BepInEx 5, vollständiges OC2DIYLevel 0.10.0; Kartenbibliotheken nach Anleitung. Spiel schließen und FastInit in `BepInEx/plugins/` ersetzen.
**Erster Start:** Konvertierung braucht Zeit und zusätzlichen Speicherplatz. Originale und Wiederherstellungsdaten liegen in `.diylevel-fastinit` jeder Karte. **Sicherungen bleiben erhalten und werden bei späteren Starts nicht automatisch gelöscht.**

## Français

- Préparation asynchrone des ressources en solo, pour l'hôte et les clients ; charge celles du niveau choisi si possible.
- Convertit les `info*` compatibles au format LZ4 au démarrage, sans changer leur chemin.
- Après confirmation, le dialogue de sauvegarde reste visible et les entrées bloquées jusqu'à la transition. Meilleure gestion du multijoueur, annulation et reconnexion. Préchargement des miniatures avec StageThumbnailPreview.

**Configuration/installation :** Overcooked! 2, BepInEx 5, paquet complet OC2DIYLevel 0.10.0 ; bibliothèques spécifiques selon la carte. Fermer le jeu et remplacer FastInit dans `BepInEx/plugins/`.
**Premier démarrage :** Conversion longue et espace supplémentaire. Originaux et données de restauration dans `.diylevel-fastinit` de chaque carte. **Les sauvegardes sont conservées et ne sont pas supprimées automatiquement aux démarrages suivants.**

## Italiano

- Preparazione asincrona di risorse per singolo, host e client; carica quelle del livello scelto se supportato.
- Converte all'avvio `info*` compatibili in LZ4 senza cambiare percorso.
- Dopo conferma, il dialogo salvataggio resta visibile con input bloccato fino al cambio scena. Migliorati passaggio multiplayer, annullamento e riconnessione. Precaricamento miniature con StageThumbnailPreview.

**Requisiti/installazione:** Overcooked! 2, BepInEx 5, pacchetto completo OC2DIYLevel 0.10.0; runtime delle mappe secondo istruzioni. Chiudere il gioco e sostituire FastInit in `BepInEx/plugins/`.
**Primo avvio:** Conversione richiede tempo e spazio aggiuntivo. Originali e registri in `.diylevel-fastinit` di ogni mappa. **I backup restano e non vengono cancellati automaticamente agli avvii successivi.**

## 한국어

- 싱글, 호스트, 클라이언트의 비동기 리소스 준비. 지원되는 경우 선택된 레벨 리소스를 로드합니다.
- 시작 시 호환 `info*` 번들을 원래 경로에서 LZ4로 변환합니다.
- 저장 확인 후 씬 전환까지 저장 선택 창을 유지하고 입력을 잠급니다. 멀티플레이 로딩 인계, 취소, 재연결 개선. StageThumbnailPreview 설치 시 썸네일 사전 생성 지원.

**요건/설치:** Overcooked! 2, BepInEx 5, 전체 OC2DIYLevel 0.10.0 패키지. 맵별 추가 런타임은 설명에 따라 설치하세요. 게임 종료 후 `BepInEx/plugins/`의 FastInit DLL을 교체하세요.
**첫 실행:** 변환에 시간과 추가 공간이 필요합니다. 각 맵의 `.diylevel-fastinit`에 원본과 복원 기록을 저장합니다. **백업은 보존되며 이후 실행 시 자동 삭제되지 않습니다.**

## Español (España)

- Preparación asíncrona de recursos para individual, anfitrión y clientes; carga los recursos del nivel seleccionado si es posible.
- Convierte los `info*` compatibles a LZ4 al iniciar, manteniendo la ruta original.
- Tras confirmar el guardado, mantiene el diálogo visible y bloquea la entrada hasta la transición. Mejora el enlace multijugador, cancelación y reconexión. Precarga de miniaturas con StageThumbnailPreview.

**Requisitos/instalación:** Overcooked! 2, BepInEx 5, OC2DIYLevel 0.10.0 completo; bibliotecas adicionales según mapa. Cierra el juego y sustituye FastInit en `BepInEx/plugins/`.
**Primer inicio:** La conversión lleva tiempo y espacio adicional. Originales y registros en `.diylevel-fastinit` de cada mapa. **Las copias se conservan y no se eliminan automáticamente en inicios posteriores.**

## 简体中文

优化 DIY 关卡加载，同时保留完整关卡目录。

- 单机、房主和客机异步准备入关资源。
- 支持时优先加载选中关卡的资源。
- 启动时将兼容的 `info*` 转为 LZ4，继续使用原文件路径。
- 确认存档后保留选档界面并锁住输入，直到切图。
- 改进联机加载衔接、取消和重连处理。
- 安装 StageThumbnailPreview 时支持缩略图预生成。

**运行要求：** Overcooked! 2、BepInEx 5，以及完整的 OC2DIYLevel 0.10.0。地图另有专用运行库要求时，仍需按地图说明安装。

**安装方式：** 关闭游戏，替换 `BepInEx/plugins/` 中已有的 FastInit DLL。

**首次启动：** 转换需要等待，并占用额外磁盘空间。原件和恢复记录保存在各地图的 `.diylevel-fastinit` 文件夹中。**转换完成后保留备份，后续启动也不会自动清理。**

## 繁體中文

- 單人、房主及客機非同步準備進關資源，支援時優先載入選中關卡資源。
- 啟動將相容 `info*` 轉成 LZ4，維持原路徑。
- 確認存檔後保留選檔畫面並鎖定輸入直至切換場景，改善連線載入銜接、取消與重連。安裝 StageThumbnailPreview 時支援縮圖預先產生。

**需求與安裝：** Overcooked! 2、BepInEx 5、完整 OC2DIYLevel 0.10.0，地圖專用執行庫依地圖說明安裝。離開遊戲，替換 `BepInEx/plugins/` 中 FastInit DLL。
**首次啟動：** 轉換需等待及額外磁碟空間。原件與恢復紀錄保存在各地圖 `.diylevel-fastinit` 資料夾。**轉換完成後保留備份，後續啟動不會自動清理。**

## Русский

- Асинхронная подготовка ресурсов для одиночной игры, хоста и клиентов; загрузка ресурсов выбранного уровня при поддержке.
- Совместимые `info*` при старте преобразуются в LZ4 с сохранением пути.
- Диалог выбора сохранения остаётся видимым, ввод блокируется до смены сцены. Улучшены передача загрузки в мультиплеере, отмена и переподключение. Предварительная загрузка миниатюр при наличии StageThumbnailPreview.

**Требования/установка:** Overcooked! 2, BepInEx 5, полный OC2DIYLevel 0.10.0; дополнительные библиотеки по инструкциям карт. Закройте игру и замените FastInit в `BepInEx/plugins/`.
**Первый запуск:** Преобразование требует времени и места. Оригиналы и записи восстановления в `.diylevel-fastinit` каждой карты. **Резервные копии сохраняются и не удаляются автоматически при последующих запусках.**

## 日本語

- ソロ、ホスト、ゲストでリソースを非同期準備し、対応する場合は選択ステージのリソースを優先読み込みします。
- 起動時に対応する `info*` を元パスのまま LZ4 に変換。
- セーブ確定後もダイアログを表示し、シーン切替まで入力をロック。マルチプレイの読み込み連携、キャンセル、再接続を改善。StageThumbnailPreview 導入時はサムネイル先読み対応。

**要件・導入：** Overcooked! 2、BepInEx 5、完全な OC2DIYLevel 0.10.0。マップ固有ランタイムは各指示に従ってください。ゲームを終了し `BepInEx/plugins/` の FastInit DLL を置換。
**初回起動：** 変換には時間と追加容量が必要。元ファイルと復元記録は各マップの `.diylevel-fastinit` に保存されます。**バックアップは保持され、以降の起動でも自動削除されません。**

## Polski

- Asynchroniczne przygotowanie zasobów dla solo, hosta i klientów; ładowanie zasobów wybranego poziomu, gdy obsługiwane.
- Przy starcie zgodne `info*` są konwertowane do LZ4 z zachowaniem ścieżki.
- Po potwierdzeniu wyboru zapisu okno pozostaje widoczne, wejście blokowane do zmiany sceny. Ulepszono przekazywanie ładowania wieloosobowego, anulowanie i ponowne łączenie. Wstępne ładowanie miniatur z StageThumbnailPreview.

**Wymagania/instalacja:** Overcooked! 2, BepInEx 5, kompletny OC2DIYLevel 0.10.0; biblioteki map według instrukcji. Zamknij grę i zastąp FastInit w `BepInEx/plugins/`.
**Pierwszy start:** Konwersja wymaga czasu i miejsca. Oryginały i zapisy przywracania w `.diylevel-fastinit` każdej mapy. **Kopie są zachowywane i nie są automatycznie usuwane przy kolejnych startach.**

## Português (Brasil)

- Preparação assíncrona de recursos para solo, anfitrião e clientes; carrega recursos da fase selecionada quando possível.
- Converte `info*` compatíveis para LZ4 na inicialização, mantendo o caminho original.
- Após confirmar o save, mantém a caixa visível e bloqueia entradas até a transição. Melhora a passagem de carregamento multiplayer, cancelamento e reconexão. Pré-carregamento de miniaturas com StageThumbnailPreview.

**Requisitos/instalação:** Overcooked! 2, BepInEx 5, pacote completo OC2DIYLevel 0.10.0; bibliotecas adicionais conforme cada mapa. Feche o jogo e substitua FastInit em `BepInEx/plugins/`.
**Primeira inicialização:** Conversão exige tempo e espaço extra. Originais e registros ficam em `.diylevel-fastinit` de cada mapa. **Backups são mantidos e não são removidos automaticamente nas próximas inicializações.**

# 1.5.1

## English

Performance: the save dialog no longer stalls for seconds when many level sets are installed.
Fixed a v1.5.0 regression: custom burger/pizza assembly was broken.

## Deutsch

- Die Speicherauswahl hängt bei vielen installierten Karten nicht mehr mehrere Sekunden.
- Behebt die Regression in v1.5.0: eigene Burger/Pizzen ließen sich nicht zusammenstellen.

## Français

- La sélection de sauvegarde ne se bloque plus plusieurs secondes avec de nombreuses cartes.
- Corrige la régression de v1.5.0 : assemblage des burgers/pizzas personnalisés.

## Italiano

- La selezione del salvataggio non si blocca più per secondi con molte mappe installate.
- Corregge la regressione v1.5.0 nell'assemblaggio di hamburger/pizze personalizzati.

## 한국어

- 많은 맵이 설치되어도 저장 선택 화면이 몇 초씩 멈추지 않습니다.
- v1.5.0에서 커스텀 버거/피자 조립이 되지 않던 문제를 수정합니다.

## Español (España)

- La selección de guardado ya no se bloquea varios segundos al instalar muchos mapas.
- Corrige la regresión de v1.5.0: montaje de hamburguesas/pizzas personalizadas.

## 简体中文

优化性能：安装大量地图后，选档界面不再卡顿数秒。
修复 v1.5.0：自定义汉堡/披萨装配失效

## 繁體中文

- 安裝大量地圖後，選檔畫面不再卡頓數秒。
- 修正 v1.5.0 自訂漢堡／披薩組裝失效。

## Русский

- Выбор сохранения больше не зависает на несколько секунд при множестве карт.
- Исправлена регрессия v1.5.0: сборка пользовательских бургеров/пицц.

## 日本語

- 多数のマップを導入してもセーブ選択画面が数秒止まらなくなります。
- v1.5.0 のカスタムバーガー・ピザの組み立て不具合を修正。

## Polski

- Wybór zapisu nie zawiesza się już na kilka sekund przy wielu mapach.
- Naprawiono regresję v1.5.0: składanie niestandardowych burgerów/pizz.

## Português (Brasil)

- A seleção de save não trava mais por segundos com muitos mapas instalados.
- Corrige a regressão da v1.5.0 na montagem de hambúrgueres/pizzas personalizados.

# 1.4.1

## English

Maintenance release — internal load-path simplification and a small bundle-leak fix; no new features.

### What's Changed
* Release 1.4.1: simplify bundle-load path by @kfyangc in https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2

**Full Changelog**: https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1

## Deutsch

Wartungsversion: vereinfachter interner Ladepfad und kleiner Fix für ein Bundle-Leck; keine neuen Funktionen.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Vollständiger Änderungsverlauf](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## Français

Version de maintenance : simplification du chargement interne et correction d'une petite fuite de bundles ; aucune nouvelle fonctionnalité.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Journal complet des modifications](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## Italiano

Versione di manutenzione: semplifica il caricamento interno e corregge una piccola perdita di bundle; nessuna nuova funzione.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Registro completo delle modifiche](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## 한국어

유지보수 버전: 내부 로드 경로를 단순화하고 작은 번들 누수를 수정합니다. 새 기능은 없습니다.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[전체 변경 내역](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## Español (España)

Versión de mantenimiento: simplifica la carga interna y corrige una pequeña fuga de paquetes; sin funciones nuevas.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Registro completo de cambios](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## 简体中文

维护版本：简化内部加载路径，修复少量资源包泄漏；没有新增功能。

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[完整变更记录](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## 繁體中文

維護版本：簡化內部載入路徑並修正少量套件洩漏；無新功能。

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[完整變更紀錄](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## Русский

Служебный выпуск: упрощена внутренняя загрузка, исправлена небольшая утечка пакетов; новых функций нет.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Полный список изменений](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## 日本語

メンテナンス版：内部読み込み経路の簡略化と小規模なバンドルリーク修正。新機能はありません。

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[変更履歴の全体](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## Polski

Wydanie konserwacyjne: uproszczenie wewnętrznego ładowania i drobna naprawa wycieku pakietów; bez nowych funkcji.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Pełna lista zmian](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

## Português (Brasil)

Versão de manutenção: simplifica o caminho de carga interno e corrige um pequeno vazamento de pacotes; sem novos recursos.

[@kfyangc — PR #2](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/2)

[Histórico completo de alterações](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.4.0...v1.4.1)

# 1.4.0

## English

### What's Changed
* Add hot sync: reload level sets from the More Levels menu (1.4.0) by @kfyangc in https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1

**Full Changelog**: https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0

## Deutsch

Fügt Hot-Sync hinzu: Levelsets direkt im Menü „More Levels“ neu laden.

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Vollständiger Änderungsverlauf](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## Français

Ajoute la synchronisation à chaud : recharger les ensembles de niveaux depuis « More Levels ».

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Journal complet des modifications](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## Italiano

Aggiunge la sincronizzazione a caldo: ricarica i gruppi dal menu «More Levels».

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Registro completo delle modifiche](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## 한국어

핫 동기화를 추가합니다. «More Levels» 메뉴에서 레벨 세트를 다시 로드할 수 있습니다.

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[전체 변경 내역](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## Español (España)

Añade sincronización en caliente: recarga los conjuntos desde el menú «More Levels».

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Registro completo de cambios](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## 简体中文

新增热同步功能：可从「更多关卡」菜单重新加载关卡集。

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[完整变更记录](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## 繁體中文

新增熱同步功能：可由「更多關卡」選單重新載入關卡集。

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[完整變更紀錄](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## Русский

Добавлена горячая синхронизация: перезагрузка наборов уровней из меню «More Levels».

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Полный список изменений](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## 日本語

ホット同期を追加：「More Levels」メニューからステージセットを再読み込みできます。

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[変更履歴の全体](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## Polski

Dodano synchronizację na żywo: ponowne wczytanie zestawów z menu „More Levels”.

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Pełna lista zmian](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

## Português (Brasil)

Adiciona sincronização dinâmica: recarregue conjuntos pelo menu “More Levels”.

[@kfyangc — PR #1](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/pull/1)

[Histórico completo de alterações](https://github.com/kfyangc/Overcooked2-DIYLevelFastInit/compare/v1.3.0...v1.4.0)

# 1.3.0

## English

**Full Changelog**: https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0

## Deutsch

[Vollständiger Änderungsverlauf](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## Français

[Journal complet des modifications](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## Italiano

[Registro completo delle modifiche](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## 한국어

[전체 변경 내역](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## Español (España)

[Registro completo de cambios](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## 简体中文

[完整变更记录](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## 繁體中文

[完整變更紀錄](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## Русский

[Полный список изменений](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## 日本語

[変更履歴の全体](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## Polski

[Pełna lista zmian](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)

## Português (Brasil)

[Histórico completo de alterações](https://github.com/kfyangc/OC2DIYLevel-DIYLevelFastInit/commits/v1.3.0)
