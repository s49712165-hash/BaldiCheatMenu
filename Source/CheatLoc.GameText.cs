using System;

namespace OpenCodeCheats
{
    public static partial class CheatLoc
    {
        // Основные игровые фразы (кнопки меню, профиль, пауза, HUD).
        // Порядок перевода: Auto, EN, RU, UK, PL, CS, SK, DE, FR, ES, PT,
        // IT, NL, SV, DA, FI, NO, RO, HU, EL, TR, BG, HR, LT, LV, ET, CA,
        // ZH, JA, KO, ID, VI.
        private static readonly string[] GamePhraseEnglish = new string[]
        {
            "New Game", "Continue", "Load Game", "New File", "Delete", "Back",
            "Exit", "Settings", "Controls", "Resume", "Pause", "Quit",
            "Normal", "Arcade", "Intense", "Strict", "Explorer", "Notebook",
            "Notebooks", "Save", "Cancel", "Yes", "No", "Play", "About",
            "Hide and Seek", "Endless Mode", "Challenges", "Field Trips", "Tutorial"
        };

        private static readonly string[] GamePhraseRussian = new string[]
        {
            "Новая игра", "Продолжить", "Загрузить игру", "Новый файл", "Удалить", "Назад",
            "Выход", "Настройки", "Управление", "Продолжить", "Пауза", "Выйти",
            "Обычный", "Аркада", "Интенсивный", "Строгий", "Исследователь", "Тетрадь",
            "Тетради", "Сохранить", "Отмена", "Да", "Нет", "Играть", "Об игре",
            "Прятки", "Бесконечный режим", "Испытания", "Экскурсии", "Обучение"
        };

        private static readonly string[][] GamePhraseTranslations = new string[][]
        {
            new string[] { "New Game", "New Game", "Новая игра", "Нова гра", "Nowa gra", "Nová hra", "Nová hra", "Neues Spiel", "Nouvelle partie", "Nueva partida", "Novo jogo", "Nuova partita", "Nieuw spel", "Nytt spel", "Nyt spil", "Uusi peli", "Nytt spill", "Joc nou", "Új játék", "Νέο παιχνίδι", "Yeni oyun", "Нова игра", "Nova igra", "Naujas žaidimas", "Jauna spēle", "Uus mäng", "Partida nova", "新游戏", "ニューゲーム", "새 게임", "Game Baru", "Trò chơi mới" },
            new string[] { "Continue", "Continue", "Продолжить", "Продовжити", "Kontynuuj", "Pokračovat", "Pokračovať", "Fortfahren", "Continuer", "Continuar", "Continuar", "Continua", "Doorgaan", "Fortsätt", "Fortsæt", "Jatka", "Fortsett", "Continuă", "Folytatás", "Συνέχεια", "Devam et", "Продължи", "Nastavi", "Tęsti", "Turpināt", "Jätka", "Continua", "继续", "続きから", "계속하기", "Lanjutkan", "Tiếp tục" },
            new string[] { "Load Game", "Load Game", "Загрузить игру", "Завантажити гру", "Wczytaj grę", "Načíst hru", "Načítať hru", "Spiel laden", "Charger la partie", "Cargar partida", "Carregar jogo", "Carica partita", "Spel laden", "Ladda spel", "Indlæs spil", "Lataa peli", "Last spill", "Încarcă jocul", "Játék betöltése", "Φόρτωση παιχνιδιού", "Oyunu yükle", "Зареди играта", "Učitaj igru", "Įkelti žaidimą", "Ielādēt spēli", "Laadi mäng", "Carrega la partida", "读取游戏", "セーブデータを読込", "게임 불러오기", "Muat Game", "Tải trò chơi" },
            new string[] { "New File", "New File", "Новый файл", "Новий файл", "Nowy plik", "Nový soubor", "Nový súbor", "Neue Datei", "Nouveau fichier", "Archivo nuevo", "Novo arquivo", "Nuovo file", "Nieuw bestand", "Ny fil", "Ny fil", "Uusi tiedosto", "Ny fil", "Fișier nou", "Új fájl", "Νέο αρχείο", "Yeni dosya", "Нов файл", "Nova datoteka", "Naujas failas", "Jauns fails", "Uus fail", "Fitxer nou", "新存档", "新規ファイル", "새 파일", "File Baru", "Tệp mới" },
            new string[] { "Delete", "Delete", "Удалить", "Видалити", "Usuń", "Odstranit", "Odstrániť", "Löschen", "Supprimer", "Eliminar", "Excluir", "Elimina", "Verwijderen", "Ta bort", "Slet", "Poista", "Slett", "Șterge", "Törlés", "Διαγραφή", "Sil", "Изтрий", "Izbriši", "Ištrinti", "Dzēst", "Kustuta", "Suprimeix", "删除", "削除", "삭제", "Hapus", "Xóa" },
            new string[] { "Back", "Back", "Назад", "Назад", "Wstecz", "Zpět", "Späť", "Zurück", "Retour", "Atrás", "Voltar", "Indietro", "Terug", "Tillbaka", "Tilbage", "Takaisin", "Tilbake", "Înapoi", "Vissza", "Πίσω", "Geri", "Назад", "Natrag", "Atgal", "Atpakaļ", "Tagasi", "Torna", "返回", "戻る", "뒤로", "Kembali", "Quay lại" },
            new string[] { "Exit", "Exit", "Выход", "Вихід", "Wyjście", "Konec", "Koniec", "Beenden", "Quitter", "Salir", "Sair", "Esci", "Afsluiten", "Avsluta", "Afslut", "Lopeta", "Avslutt", "Ieși", "Kilépés", "Έξοδος", "Çıkış", "Изход", "Izlaz", "Išeiti", "Iziet", "Välju", "Surt", "退出", "終了", "종료", "Keluar", "Thoát" },
            new string[] { "Settings", "Settings", "Настройки", "Налаштування", "Ustawienia", "Nastavení", "Nastavenia", "Einstellungen", "Paramètres", "Ajustes", "Configurações", "Impostazioni", "Instellingen", "Inställningar", "Indstillinger", "Asetukset", "Innstillinger", "Setări", "Beállítások", "Ρυθμίσεις", "Ayarlar", "Настройки", "Postavke", "Nustatymai", "Iestatījumi", "Seaded", "Configuració", "设置", "設定", "설정", "Pengaturan", "Cài đặt" },
            new string[] { "Controls", "Controls", "Управление", "Керування", "Sterowanie", "Ovládání", "Ovládanie", "Steuerung", "Commandes", "Controles", "Controles", "Controlli", "Besturing", "Kontroller", "Styring", "Ohjaimet", "Kontroller", "Controale", "Vezérlés", "Χειριστήρια", "Kontroller", "Контроли", "Kontrole", "Valdikliai", "Vadība", "Juhtimine", "Controls", "操作", "操作方法", "조작법", "Kontrol", "Điều khiển" },
            new string[] { "Resume", "Resume", "Продолжить", "Продовжити", "Kontynuuj", "Pokračovat", "Pokračovať", "Fortfahren", "Reprendre", "Continuar", "Continuar", "Riprendi", "Hervatten", "Fortsätt", "Fortsæt", "Jatka", "Fortsett", "Continuă", "Folytatás", "Συνέχεια", "Devam et", "Продължи", "Nastavi", "Tęsti", "Turpināt", "Jätka", "Continua", "继续", "再開", "계속하기", "Lanjutkan", "Tiếp tục" },
            new string[] { "Pause", "Pause", "Пауза", "Пауза", "Pauza", "Pauza", "Pauza", "Pause", "Pause", "Pausa", "Pausa", "Pausa", "Pauze", "Paus", "Pause", "Tauko", "Pause", "Pauză", "Szünet", "Παύση", "Duraklat", "Пауза", "Pauza", "Pristabdyti", "Pauze", "Paus", "Pausa", "暂停", "一時停止", "일시정지", "Jeda", "Tạm dừng" },
            new string[] { "Quit", "Quit", "Выйти", "Вийти", "Wyjdź", "Ukončit", "Ukončiť", "Beenden", "Quitter", "Salir", "Sair", "Esci", "Afsluiten", "Avsluta", "Afslut", "Lopeta", "Avslutt", "Ieși", "Kilépés", "Έξοδος", "Çık", "Излез", "Izađi", "Išeiti", "Iziet", "Välju", "Surt", "退出", "終了", "종료", "Keluar", "Thoát" },
            new string[] { "Normal", "Normal", "Обычный", "Звичайний", "Normalny", "Normální", "Normálny", "Normal", "Normal", "Normal", "Normal", "Normale", "Normaal", "Normal", "Normal", "Normaali", "Normal", "Normal", "Normál", "Κανονική", "Normal", "Нормален", "Normalno", "Įprastas", "Normāls", "Tavaline", "Normal", "普通", "ノーマル", "일반", "Normal", "Thường" },
            new string[] { "Arcade", "Arcade", "Аркада", "Аркада", "Arcade", "Arkáda", "Arkáda", "Arcade", "Arcade", "Arcade", "Arcade", "Arcade", "Arcade", "Arkad", "Arkade", "Arcade", "Arkade", "Arcade", "Arcade", "Arcade", "Arcade", "Аркада", "Arkada", "Arkada", "Arkāde", "Arkaad", "Arcade", "街机", "アーケード", "아케이드", "Arkade", "Arcade" },
            new string[] { "Intense", "Intense", "Интенсивный", "Інтенсивний", "Intensywny", "Intenzivní", "Intenzívny", "Intensiv", "Intense", "Intenso", "Intenso", "Intenso", "Intens", "Intensiv", "Intens", "Intensiivinen", "Intens", "Intens", "Intenzív", "Έντονη", "Yoğun", "Интензивен", "Intenzivno", "Intensyvus", "Intensīvs", "Intensiivne", "Intens", "激烈", "激しい", "격렬", "Intens", "Khốc liệt" },
            new string[] { "Strict", "Strict", "Строгий", "Суворий", "Ścisły", "Přísný", "Prísny", "Strikt", "Strict", "Estricto", "Rigoroso", "Severo", "Strikt", "Strikt", "Streng", "Tiukka", "Streng", "Strict", "Szigorú", "Αυστηρή", "Katı", "Строг", "Striktno", "Griežtas", "Stingrs", "Range", "Estricte", "严格", "ストリクト", "엄격", "Ketat", "Nghiêm ngặt" },
            new string[] { "Explorer", "Explorer", "Исследователь", "Дослідник", "Odkrywca", "Průzkumník", "Prieskumník", "Entdecker", "Explorateur", "Explorador", "Explorador", "Esploratore", "Verkenner", "Upptäcktsresande", "Opdagelsesrejsende", "Tutkija", "Utforsker", "Explorator", "Felfedező", "Εξερευνητής", "Kaşif", "Изследовател", "Istraživač", "Tyrinėtojas", "Pētnieks", "Uurija", "Explorador", "探索者", "探索モード", "탐험가", "Penjelajah", "Khám phá" },
            new string[] { "Notebook", "Notebook", "Тетрадь", "Зошит", "Zeszyt", "Sešit", "Zošit", "Heft", "Cahier", "Cuaderno", "Caderno", "Quaderno", "Schrift", "Anteckningsbok", "Notesbog", "Vihko", "Notatbok", "Caiet", "Füzet", "Τετράδιο", "Defter", "Тетрадка", "Bilježnica", "Sąsiuvinis", "Burtnīca", "Vihik", "Quadern", "笔记本", "ノート", "노트", "Buku catatan", "Vở" },
            new string[] { "Notebooks", "Notebooks", "Тетради", "Зошити", "Zeszyty", "Sešity", "Zošity", "Hefte", "Cahiers", "Cuadernos", "Cadernos", "Quaderni", "Schriften", "Anteckningsböcker", "Notesbøger", "Vihkot", "Notatbøker", "Caiete", "Füzetek", "Τετράδια", "Defterler", "Тетрадки", "Bilježnice", "Sąsiuviniai", "Burtnīcas", "Vihikud", "Quaderns", "笔记本", "ノート", "노트", "Buku catatan", "Vở" },
            new string[] { "Save", "Save", "Сохранить", "Зберегти", "Zapisz", "Uložit", "Uložiť", "Speichern", "Sauvegarder", "Guardar", "Salvar", "Salva", "Opslaan", "Spara", "Gem", "Tallenna", "Lagre", "Salvează", "Mentés", "Αποθήκευση", "Kaydet", "Запази", "Spremi", "Išsaugoti", "Saglabāt", "Salvesta", "Desa", "保存", "保存", "저장", "Simpan", "Lưu" },
            new string[] { "Cancel", "Cancel", "Отмена", "Скасувати", "Anuluj", "Zrušit", "Zrušiť", "Abbrechen", "Annuler", "Cancelar", "Cancelar", "Annulla", "Annuleren", "Avbryt", "Annuller", "Peruuta", "Avbryt", "Anulează", "Mégse", "Ακύρωση", "İptal", "Отказ", "Odustani", "Atšaukti", "Atcelt", "Tühista", "Cancel·la", "取消", "キャンセル", "취소", "Batal", "Hủy" },
            new string[] { "Yes", "Yes", "Да", "Так", "Tak", "Ano", "Áno", "Ja", "Oui", "Sí", "Sim", "Sì", "Ja", "Ja", "Ja", "Kyllä", "Ja", "Da", "Igen", "Ναι", "Evet", "Да", "Da", "Taip", "Jā", "Jah", "Sí", "是", "はい", "예", "Ya", "Có" },
            new string[] { "No", "No", "Нет", "Ні", "Nie", "Ne", "Nie", "Nein", "Non", "No", "Não", "No", "Nee", "Nej", "Nej", "Ei", "Nei", "Nu", "Nem", "Όχι", "Hayır", "Не", "Ne", "Ne", "Nē", "Ei", "No", "否", "いいえ", "아니요", "Tidak", "Không" },
            new string[] { "Play", "Play", "Играть", "Грати", "Graj", "Hrát", "Hrať", "Spielen", "Jouer", "Jugar", "Jogar", "Gioca", "Spelen", "Spela", "Spil", "Pelaa", "Spill", "Joacă", "Játék", "Παίξε", "Oyna", "Играй", "Igraj", "Žaisti", "Spēlēt", "Mängi", "Jugar", "玩", "プレイ", "플레이", "Main", "Chơi" },
            new string[] { "About", "About", "Об игре", "Про гру", "O grze", "O hře", "O hre", "Über", "À propos", "Acerca de", "Sobre", "Informazioni", "Over", "Om", "Om", "Tietoja", "Om", "Despre", "Névjegy", "Σχετικά", "Hakkında", "За играта", "O igri", "Apie", "Par", "Teave", "Quant a", "关于", "ゲームについて", "게임 정보", "Tentang", "Về trò chơi" },
            new string[] { "Hide and Seek", "Hide and Seek", "Прятки", "Хованки", "Zabawa w chowanego", "Schovávaná", "Schovávačka", "Versteckspiel", "Cache-cache", "Escondite", "Esconde-esconde", "Nascondino", "Verstoppertje", "Kurragömma", "Gemmeleg", "Piiloleikki", "Gjemsel", "De-a ascunselea", "Bújócska", "Κρυφτό", "Saklambaç", "Криеница", "Skrivača", "Slėpynės", "Paslēpes", "Peitusemäng", "Amagar a amagar", "躲猫猫", "かくれんぼ", "술래잡기", "Petak umpet", "Trốn tìm" },
            new string[] { "Endless Mode", "Endless Mode", "Бесконечный режим", "Нескінченний режим", "Tryb nieskończony", "Nekonečný režim", "Nekonečný režim", "Endlosmodus", "Mode sans fin", "Modo infinito", "Modo infinito", "Modalità infinita", "Eindeloze modus", "Oändligt läge", "Endeløs tilstand", "Loputon tila", "Endeløs modus", "Mod infinit", "Végtelen mód", "Ατελείωτη λειτουργία", "Sonsuz mod", "Безкраен режим", "Beskrajni način", "Begalinis režimas", "Bezgalīgais režims", "Lõputu režiim", "Mode infinit", "无尽模式", "エンドレスモード", "무한 모드", "Mode Tanpa Batas", "Chế độ vô tận" },
            new string[] { "Challenges", "Challenges", "Испытания", "Випробування", "Wyzwania", "Výzvy", "Výzvy", "Herausforderungen", "Défis", "Desafíos", "Desafios", "Sfide", "Uitdagingen", "Utmaningar", "Udfordringer", "Haasteet", "Utfordringer", "Provocări", "Kihívások", "Προκλήσεις", "Mücadeleler", "Предизвикателства", "Izazovi", "Iššūkiai", "Izaicinājumi", "Väljakutsed", "Reptes", "挑战", "チャレンジ", "도전", "Tantangan", "Thử thách" },
            new string[] { "Field Trips", "Field Trips", "Экскурсии", "Екскурсії", "Wycieczki", "Výlety", "Výlety", "Ausflüge", "Excursions", "Excursiones", "Excursões", "Gite", "Schoolreizen", "Utflykter", "Udflugter", "Retket", "Utflukter", "Excursii", "Kirándulások", "Εκδρομές", "Geziler", "Екскурзии", "Izleti", "Ekskursijos", "Ekskursijas", "Ekskursioonid", "Excursions", "远足", "修学旅行", "소풍", "Kunjungan Lapangan", "Chuyến đi thực tế" },
            new string[] { "Tutorial", "Tutorial", "Обучение", "Навчання", "Samouczek", "Návod", "Návod", "Anleitung", "Tutoriel", "Tutorial", "Tutorial", "Tutorial", "Handleiding", "Handledningar", "Vejledning", "Opastus", "Opplæring", "Tutorial", "Útmutató", "Οδηγίες", "Öğretici", "Урок", "Vodič", "Pamoka", "Pamācība", "Õpetus", "Tutorial", "教程", "チュートリアル", "튜토리얼", "Tutorial", "Hướng dẫn" }
        };

        private static string DirectGameTranslation(string text)
        {
            try
            {
                if (string.IsNullOrEmpty(text))
                {
                    return null;
                }
                int index = ResolvedIndex;
                if (index <= 0 || index >= Languages.Length)
                {
                    index = EnglishIndex;
                }
                string trimmed = text.Trim();
                for (int i = 0; i < GamePhraseEnglish.Length; i++)
                {
                    bool englishMatch = string.Equals(trimmed, GamePhraseEnglish[i],
                        StringComparison.OrdinalIgnoreCase);
                    bool russianMatch = string.Equals(trimmed, GamePhraseRussian[i],
                        StringComparison.OrdinalIgnoreCase);
                    if (!englishMatch && !russianMatch)
                    {
                        continue;
                    }
                    string[] row = GamePhraseTranslations[i];
                    if (index < 0 || index >= row.Length)
                    {
                        return null;
                    }
                    string value = row[index];
                    if (string.IsNullOrEmpty(value))
                    {
                        return null;
                    }
                    string prefix = text.Substring(0, text.IndexOf(trimmed[0]));
                    string suffix = trimmed.Length < text.Length
                        ? text.Substring(text.IndexOf(trimmed[0]) + trimmed.Length)
                        : "";
                    return prefix + value + suffix;
                }
            }
            catch (Exception)
            {
            }
            return null;
        }
    }
}
