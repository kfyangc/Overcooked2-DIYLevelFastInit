using System;
using System.Collections.Generic;
using System.Globalization;

namespace DIYLevelFastInit
{
    /// <summary>Stable keys for every player-visible localized string.</summary>
    internal enum TextKey
    {
        HudInfoChecking,
        HudLevelsRefreshing,
        HudCommonOptimizing,
        HudCommonOptimizingFile,
        HelpDuplicates,
        HelpRead,
        HelpReadFix,
        HelpLoading,
        OpenLogFolder,
        Count
    }
    /// <summary>
    /// Player-visible text resolves dynamically via Get/Format; diagnostic logs stay English.
    /// </summary>
    internal static class I18n
    {
        internal static readonly SupportedLanguages[] AllLanguages = new[]
        {
            SupportedLanguages.English,
            SupportedLanguages.Chinese,
            SupportedLanguages.ChineseTraditional,
            SupportedLanguages.Japanese,
            SupportedLanguages.Korean,
            SupportedLanguages.French,
            SupportedLanguages.Italian,
            SupportedLanguages.German,
            SupportedLanguages.Spanish,
            SupportedLanguages.Russian,
            SupportedLanguages.Polish,
            SupportedLanguages.Brazilian
        };

        private static readonly string[] EnglishTable = BuildEnglish();
        private static readonly Dictionary<SupportedLanguages, string[]> Tables = BuildAllTables();

        // Optional override for isolated offline tests.
        internal static SupportedLanguages? LanguageOverride { get; set; }

        internal static SupportedLanguages CurrentLanguage
        {
            get
            {
                if (LanguageOverride.HasValue) return LanguageOverride.Value;
                try { return Localization.GetLanguage(); }
                catch { return SupportedLanguages.English; }
            }
        }


        internal static string Get(TextKey key)
        {
            return Get(CurrentLanguage, key);
        }

        internal static string Get(SupportedLanguages language, TextKey key)
        {
            int index = (int)key;
            if (index < 0 || index >= (int)TextKey.Count) return string.Empty;
            string[] table;
            if (Tables.TryGetValue(language, out table))
            {
                string value = table[index];
                if (!string.IsNullOrEmpty(value)) return value;
            }
            return EnglishTable[index] ?? string.Empty;
        }

        internal static string Format(TextKey key, params object[] args)
        {
            return Format(CurrentLanguage, key, args);
        }

        internal static string Format(SupportedLanguages language, TextKey key, params object[] args)
        {
            string pattern = Get(language, key);
            if (args == null || args.Length == 0) return pattern;
            try { return string.Format(CultureInfo.InvariantCulture, pattern, args); }
            catch
            {
                try { return string.Format(CultureInfo.InvariantCulture, Get(SupportedLanguages.English, key), args); }
                catch { return pattern; }
            }
        }


        private static Dictionary<SupportedLanguages, string[]> BuildAllTables()
        {
            return new Dictionary<SupportedLanguages, string[]>
            {
                { SupportedLanguages.English, EnglishTable },
                { SupportedLanguages.Chinese, BuildChinese() },
                { SupportedLanguages.ChineseTraditional, BuildChineseTraditional() },
                { SupportedLanguages.Japanese, BuildJapanese() },
                { SupportedLanguages.Korean, BuildKorean() },
                { SupportedLanguages.French, BuildFrench() },
                { SupportedLanguages.Italian, BuildItalian() },
                { SupportedLanguages.German, BuildGerman() },
                { SupportedLanguages.Spanish, BuildSpanish() },
                { SupportedLanguages.Russian, BuildRussian() },
                { SupportedLanguages.Polish, BuildPolish() },
                { SupportedLanguages.Brazilian, BuildBrazilian() }
            };
        }

        private static string[] NewTable()
        {
            return new string[(int)TextKey.Count];
        }

        private static string[] BuildEnglish()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY info checking {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY levels refreshing";
            t[(int)TextKey.HudCommonOptimizing] = "Preparing shared maps {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparing shared maps {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Two locations contain the same file name. Recipes may be affected.";

            t[(int)TextKey.HelpRead] = "A required file could not be opened.";
            t[(int)TextKey.HelpReadFix] = "Wait for copying and extraction to finish, then restart. If it persists, check the installation folder and version.";



            t[(int)TextKey.HelpLoading] = "Still loading. No need to click again.";
            t[(int)TextKey.OpenLogFolder] = "Open log folder";
            return t;
        }

        private static string[] BuildChinese()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY 关卡包检查中 {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 关卡列表刷新中";
            t[(int)TextKey.HudCommonOptimizing] = "正在准备通用地图素材 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "正在准备通用地图素材 {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "两处都有同名素材，可能影响菜谱。";

            t[(int)TextKey.HelpRead] = "游戏打不开需要的文件。";
            t[(int)TextKey.HelpReadFix] = "等复制和解压结束后再重开游戏。仍失败就核对安装位置和版本。";



            t[(int)TextKey.HelpLoading] = "还在加载，不用重复点击。";
            t[(int)TextKey.OpenLogFolder] = "打开日志目录";
            return t;
        }

        private static string[] BuildChineseTraditional()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY 關卡包檢查中 {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 關卡清單重新整理中";
            t[(int)TextKey.HudCommonOptimizing] = "正在準備共用地圖素材 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "正在準備共用地圖素材 {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "兩處都有同名素材，可能影響食譜。";

            t[(int)TextKey.HelpRead] = "遊戲無法開啟需要的檔案。";
            t[(int)TextKey.HelpReadFix] = "等複製和解壓縮結束後再重開遊戲。仍失敗請核對安裝位置和版本。";



            t[(int)TextKey.HelpLoading] = "還在載入，不用重複點擊。";
            t[(int)TextKey.OpenLogFolder] = "開啟記錄檔資料夾";
            return t;
        }

        private static string[] BuildJapanese()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY バンドル確認中 {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY ステージ一覧を更新中";
            t[(int)TextKey.HudCommonOptimizing] = "共通のマップ素材を準備中 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "共通のマップ素材を準備中 {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "同名の素材が2か所にあり、レシピに影響する場合があります。";

            t[(int)TextKey.HelpRead] = "必要なファイルを開けません。";
            t[(int)TextKey.HelpReadFix] = "コピーと展開が終わったら再起動してください。直らない場合は導入先とバージョンを確認してください。";



            t[(int)TextKey.HelpLoading] = "読み込み中です。連打は不要です。";
            t[(int)TextKey.OpenLogFolder] = "ログフォルダーを開く";
            return t;
        }

        private static string[] BuildKorean()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY 번들 확인 중 {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY 레벨 새로고침 중";
            t[(int)TextKey.HudCommonOptimizing] = "공용 맵 파일 준비 중 {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "공용 맵 파일 준비 중 {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "두 곳에 이름이 같은 파일이 있어 레시피에 영향을 줄 수 있습니다.";

            t[(int)TextKey.HelpRead] = "필요한 파일을 열 수 없습니다.";
            t[(int)TextKey.HelpReadFix] = "복사와 압축 해제가 끝나면 게임을 다시 시작하세요. 계속 실패하면 설치 위치와 버전을 확인하세요.";



            t[(int)TextKey.HelpLoading] = "로딩 중입니다. 다시 누르지 마세요.";
            t[(int)TextKey.OpenLogFolder] = "로그 폴더 열기";
            return t;
        }

        private static string[] BuildFrench()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY vérification {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY actualisation des niveaux";
            t[(int)TextKey.HudCommonOptimizing] = "Préparation des cartes {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Préparation des cartes {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Deux fichiers portent le même nom. Des recettes peuvent manquer.";

            t[(int)TextKey.HelpRead] = "Impossible d’ouvrir un fichier requis.";
            t[(int)TextKey.HelpReadFix] = "Attendez la fin de la copie et de l’extraction puis relancez. Si besoin, vérifiez le dossier et la version.";



            t[(int)TextKey.HelpLoading] = "Chargement en cours. Inutile de recliquer.";
            t[(int)TextKey.OpenLogFolder] = "Ouvrir le dossier des journaux";
            return t;
        }

        private static string[] BuildItalian()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY controllo {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY aggiornamento livelli";
            t[(int)TextKey.HudCommonOptimizing] = "Preparazione delle mappe {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparazione delle mappe {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Due file hanno lo stesso nome. Potrebbero mancare ricette.";

            t[(int)TextKey.HelpRead] = "Impossibile aprire un file necessario.";
            t[(int)TextKey.HelpReadFix] = "Attendi la fine della copia e dell’estrazione e riavvia. Se il problema persiste, controlla cartella e versione.";



            t[(int)TextKey.HelpLoading] = "Caricamento in corso. Non occorre premere di nuovo.";
            t[(int)TextKey.OpenLogFolder] = "Apri cartella dei log";
            return t;
        }

        private static string[] BuildGerman()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY Pakete prüfen {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY Level aktualisieren";
            t[(int)TextKey.HudCommonOptimizing] = "Kartendaten vorbereiten {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Kartendaten vorbereiten {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Gleichnamige Dateien an zwei Orten können Rezepte beeinträchtigen.";

            t[(int)TextKey.HelpRead] = "Eine benötigte Datei lässt sich nicht öffnen.";
            t[(int)TextKey.HelpReadFix] = "Starte nach dem Kopieren und Entpacken neu. Prüfe bei weiteren Fehlern Ordner und Version.";



            t[(int)TextKey.HelpLoading] = "Lädt noch. Nicht erneut drücken.";
            t[(int)TextKey.OpenLogFolder] = "Logordner öffnen";
            return t;
        }

        private static string[] BuildSpanish()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY comprobando {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY actualizando niveles";
            t[(int)TextKey.HudCommonOptimizing] = "Preparando mapas {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparando mapas {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Hay dos archivos con el mismo nombre. Puede que falten recetas.";

            t[(int)TextKey.HelpRead] = "No se puede abrir un archivo necesario.";
            t[(int)TextKey.HelpReadFix] = "Reinicia cuando termine la copia y extracción. Si persiste, revisa la carpeta y la versión.";



            t[(int)TextKey.HelpLoading] = "Cargando. No hace falta volver a pulsar.";
            t[(int)TextKey.OpenLogFolder] = "Abrir carpeta de registros";
            return t;
        }

        private static string[] BuildRussian()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY проверка {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY обновление уровней";
            t[(int)TextKey.HudCommonOptimizing] = "Подготовка данных карт {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Подготовка данных карт {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "У двух файлов одинаковое имя. Возможны ошибки в рецептах.";

            t[(int)TextKey.HelpRead] = "Не удалось открыть нужный файл.";
            t[(int)TextKey.HelpReadFix] = "Дождитесь окончания копирования и распаковки, затем перезапустите игру. Если не помогло, проверьте папку и версию.";



            t[(int)TextKey.HelpLoading] = "Идёт загрузка. Повторно нажимать не нужно.";
            t[(int)TextKey.OpenLogFolder] = "Открыть папку журналов";
            return t;
        }

        private static string[] BuildPolish()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY sprawdzanie {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY odświeżanie poziomów";
            t[(int)TextKey.HudCommonOptimizing] = "Przygotowywanie map {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Przygotowywanie map {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Dwa pliki mają tę samą nazwę. Może to wpływać na przepisy.";

            t[(int)TextKey.HelpRead] = "Nie można otworzyć potrzebnego pliku.";
            t[(int)TextKey.HelpReadFix] = "Poczekaj na koniec kopiowania i wypakowywania, potem uruchom grę ponownie. Jeśli to nie pomoże, sprawdź folder i wersję.";



            t[(int)TextKey.HelpLoading] = "Wczytywanie trwa. Nie naciskaj ponownie.";
            t[(int)TextKey.OpenLogFolder] = "Otwórz folder logów";
            return t;
        }

        private static string[] BuildBrazilian()
        {
            string[] t = NewTable();


            t[(int)TextKey.HudInfoChecking] = "DIY verificando {0}/{1}";
            t[(int)TextKey.HudLevelsRefreshing] = "DIY atualizando fases";
            t[(int)TextKey.HudCommonOptimizing] = "Preparando mapas {0}/{1}";
            t[(int)TextKey.HudCommonOptimizingFile] = "Preparando mapas {0}/{1} · {2}";


            t[(int)TextKey.HelpDuplicates] = "Há dois arquivos com o mesmo nome. Isso pode afetar as receitas.";

            t[(int)TextKey.HelpRead] = "Não foi possível abrir um arquivo necessário.";
            t[(int)TextKey.HelpReadFix] = "Espere a cópia e a extração terminarem e reinicie. Se persistir, confira a pasta e a versão.";



            t[(int)TextKey.HelpLoading] = "Carregando. Não precisa clicar de novo.";
            t[(int)TextKey.OpenLogFolder] = "Abrir pasta de logs";
            return t;
        }
    }
}
