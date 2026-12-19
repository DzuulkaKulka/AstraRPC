# AstraRPC

**Pomysł i prowadzenie projektu** · [@DzuulkaKulka](https://github.com/DzuulkaKulka)<br>
**Współautor** · [@codex](https://github.com/codex)

Projekt powstał w 100% z GPT-6.3 Astra.

AstraRPC wyświetla narzędzia AI na profilu Discord przez lokalne połączenie IPC.
Na Windows działa w zasobniku systemowym. Na macOS i Linuksie działa w tle jako usługa użytkownika.
Nie wymaga bota, tokenu użytkownika ani wtyczki do Discorda.

[macOS — prompt i skrypt](#macos) · [Linux — prompt i skrypt](#linux) · [Windows — skrypt](#instalacja-ze-źródeł)

## Najprostsza instalacja z pomocą AI

Uruchom aplikację Discord. Wybierz prompt dla swojego systemu i wklej go do asystenta AI,
który może uruchamiać polecenia na Twoim komputerze, np. Codexa lub Claude Code.
Link do projektu jest już w treści. Nie musisz samodzielnie uruchamiać skryptów.

### Windows

```text
Zainstaluj i uruchom na moim komputerze z Windows aplikację AstraRPC z repozytorium
https://github.com/DzuulkaKulka/AstraRPC

Pobierz projekt, przeczytaj README i sprawdź kod oraz skrypt przed uruchomieniem.
Sprawdź wymagania i pomóż mi doinstalować brakujące narzędzia z oficjalnych źródeł.
Wykonaj instalację zgodnie z README. Włącz autostart i ukryj nazwę projektu.
Sprawdź, czy AstraRPC działa i czy Discord przyjął aktywność.
Na koniec powiedz mi, jak otworzyć ustawienia obok zegara.
```

### Linux

```text
Zainstaluj i uruchom na moim Linuksie AstraRPC z repozytorium
https://github.com/DzuulkaKulka/AstraRPC

Przeczytaj README i sprawdź kod oraz install.sh przed uruchomieniem.
Sprawdź Git, Bash, .NET SDK 10 i dostępność systemd dla mojego użytkownika.
Pomóż mi doinstalować brakujące narzędzia z oficjalnych źródeł.
Uruchom bash install.sh bez sudo. Włącz autostart, ukryj projekt i włącz limit 5 h.
Jeśli nie ma systemd, użyj --no-start i zaproponuj autostart dla mojego pulpitu.
Sprawdź działanie programu i połączenie z Discordem. Pokaż mi, jak zmienić ustawienia.
```

### macOS

```text
Zainstaluj i uruchom na moim Macu AstraRPC z repozytorium
https://github.com/DzuulkaKulka/AstraRPC

Przeczytaj README i sprawdź kod oraz install.sh przed uruchomieniem.
Sprawdź, czy mam Git i .NET SDK 10 dla mojego procesora (Apple Silicon lub Intel).
Pomóż mi doinstalować brakujące narzędzia z oficjalnych źródeł.
Uruchom bash install.sh bez sudo w mojej sesji użytkownika. Ukryj nazwę projektu
i włącz limit 5 h. Sprawdź autostart LaunchAgent i połączenie z Discordem.
Pokaż mi, jak zmieniać ustawienia i jak zatrzymać program.
```

## Instalacja skryptem na macOS

Uruchom desktopowego Discorda. Potrzebujesz Gita i .NET SDK 10 dla swojego Maca.
W aplikacji Terminal, po zalogowaniu na swoje konto, wykonaj bez `sudo`

```bash
git clone https://github.com/DzuulkaKulka/AstraRPC.git
cd AstraRPC
bash install.sh
```

Instalator kompiluje program, uruchamia testy i dodaje LaunchAgent, który startuje
teraz i przy kolejnych logowaniach. Program działa w tle bez ikony w pasku menu.
Jeśli istnieje `~/.claude/settings.json` bez `statusLine`, skrypt zapisze kopię
i doda obsługę limitu Claude Code. Aby to pominąć, użyj `bash install.sh --skip-claude`.

```bash
launchctl print "gui/$(id -u)/io.github.dzuulkakulka.astrarpc"
~/.local/bin/astrarpc --status
~/.local/bin/astrarpc --check
```

Na macOS AstraRPC wykrywa procesy użytkownika po nazwach plików wykonywalnych.
Nie odczytuje kart przeglądarki ani tytułów okien. Projekt i model pobiera z sesji
Codexa i Claude Code. Uruchomienie CLI wyłącznie jako proces `node` może nie zostać
wykryte. Połączenie z Discordem korzysta z lokalnego gniazda w katalogu tymczasowym
użytkownika. [Ustawienia w terminalu](#sterowanie-na-macos-i-linuksie) działają tak samo jak na Linuksie.

Aktualizacja wymaga `git pull --ff-only` oraz ponownego `bash install.sh` w katalogu projektu.
Aby zatrzymać usługę do następnego logowania, wykonaj

```bash
launchctl bootout "gui/$(id -u)/io.github.dzuulkakulka.astrarpc"
```

Aby odinstalować program, po zatrzymaniu usuń plik
`~/Library/LaunchAgents/io.github.dzuulkakulka.astrarpc.plist`, wpis `statusLine`
wskazujący na AstraRPC, plik `~/.local/bin/astrarpc` i katalogi
`~/.local/lib/astrarpc` oraz `~/Library/Application Support/AstraRPC`.

## Instalacja skryptem na Linuksie

Potrzebujesz Gita, Basha, .NET SDK 10 i desktopowego Discorda. Do autostartu
potrzebna jest sesja użytkownika systemd. W terminalu swojego użytkownika wykonaj

```bash
git clone https://github.com/DzuulkaKulka/AstraRPC.git
cd AstraRPC
bash install.sh
```

Instalator buduje program, uruchamia testy i włącza usługę `astrarpc.service`.
Nie używaj `sudo`. Jeśli masz plik `~/.claude/settings.json` bez wpisu `statusLine`,
skrypt zapisze kopię i doda obsługę limitu Claude Code. Możesz to pominąć przez
`bash install.sh --skip-claude`. Bez systemd użyj `bash install.sh --no-start`,
a następnie uruchom `~/.local/bin/astrarpc --run` w terminalu.

Stan usługi na Linuksie sprawdzisz przez `systemctl --user status astrarpc`.

## Sterowanie na macOS i Linuksie

Domyślnie nazwy projektów są ukryte, a limit i wspólna karta włączone.
Zmiany wchodzą w życie przy kolejnym odczycie, zwykle w ciągu 8 sekund.

```bash
~/.local/bin/astrarpc --status          # ustawienia i ostatnia odpowiedź IPC
~/.local/bin/astrarpc --check           # podgląd bez publikacji
~/.local/bin/astrarpc --set project off
~/.local/bin/astrarpc --set limit on
~/.local/bin/astrarpc --set both on
~/.local/bin/astrarpc --set separate off
~/.local/bin/astrarpc --set preferred auto
~/.local/bin/astrarpc --set paused off
```

Przełączniki przyjmują `on` lub `off`. Dla `preferred` wybierz `auto`, `Codex`,
`"Claude Code"`, `Cursor`, `Antigravity` albo `ChatGPT`.

### Diagnostyka i odinstalowanie na Linuksie

Na Linuksie program
rozpoznaje procesy bieżącego użytkownika przez `/proc`. Nie odczytuje aktywnego okna
ani projektów z tytułów edytorów. Model i projekt pobiera z sesji Codexa i Claude Code.
Klient ChatGPT musi mieć proces o nazwie `chatgpt`. Karty przeglądarki nie są wykrywane.

Jeśli Discord nie przyjmuje aktywności, sprawdź `journalctl --user -u astrarpc -n 20`.
AstraRPC szuka gniazd `discord-ipc-0` do `discord-ipc-9` w `$XDG_RUNTIME_DIR`
i podkatalogach `app/com.discordapp.Discord` oraz `snap.discord`.

Aby zaktualizować, w katalogu repozytorium wykonaj `git pull --ff-only` i ponownie
`bash install.sh`. Aby odinstalować, wyłącz usługę przez
`systemctl --user disable --now astrarpc`, usuń jej plik z
`~/.config/systemd/user/` i wykonaj `systemctl --user daemon-reload`.
Usuń wpis `statusLine` wskazujący na AstraRPC, plik `~/.local/bin/astrarpc`
i katalogi `~/.local/lib/astrarpc` oraz `~/.local/share/AstraRPC`.
Jeśli zmieniono `XDG_CONFIG_HOME` lub `XDG_DATA_HOME`, użyj odpowiednich ścieżek.

## Obsługa na Windows

Kliknij prawym przyciskiem fioletową gwiazdkę obok zegara, aby zobaczyć podgląd.
Menu zachowuje stały rozmiar przy przełączaniu aplikacji. Długie nazwy projektów
są skracane w podglądzie niezależnie od długości tekstu na karcie Discorda.
**Pokaż nazwę projektu** jest domyślnie wyłączone. Włączenie zapisuje wybór między uruchomieniami.
**Pierwszeństwo** pozwala wskazać aplikację do następnego restartu.

**Pokaż oba • Codex i Claude** łączy oba narzędzia na jednej karcie Codexa.
Pierwszy wiersz opisuje Codexa, drugi Claude Code. Po zamknięciu jednego narzędzia
drugie pozostaje aktywne. Ręczne nadanie pierwszeństwa innej otwartej aplikacji
wyświetla ją samą. Opcja **Osobne karty** wysyła dwa zgłoszenia RPC.
Discord może pokazać tylko jedno z nich, nawet gdy potwierdzi odbiór obu.

**Pokaż zużycie limitu 5 h** steruje publikacją procentów niezależnie od nazw projektów.
Domyślnie jest włączone. Brak odczytu sygnalizuje wyłącznie menu w zasobniku.
Przełączniki widoczności i układu są zapamiętywane po restarcie.
Możesz też wstrzymać aktywność, wyłączyć autostart lub zakończyć proces.

Program co 8 sekund sprawdza procesy bieżącej sesji Windows. Domyślnie preferuje Codexa
i Claude Code. W tej grupie decyduje aktywne okno, potem czas aktualizacji sesji.
Po zamknięciu wszystkich wykrytych aplikacji program rozłącza IPC. Po ponownym
uruchomieniu Discorda przywrócenie statusu może potrwać około pół minuty.
Widoczność dla znajomych zależy od ustawień prywatności aktywności Discorda.

| Aplikacja | Źródło | Dostępne pola |
| --- | --- | --- |
| Codex | proces codex.exe oraz lokalne sesje JSONL | folder, ostatni model, odczyt limitu 300 minut |
| Claude Code | proces claude.exe, rejestr sesji i lokalne logi | folder, model, limit 5h z [statusLine](https://code.claude.com/docs/en/statusline) |
| Cursor i Antigravity | okno edytora | projekt przy tytule w formacie plik - projekt - edytor |
| ChatGPT | okno aplikacji Windows | nazwa aplikacji |

Nie wykrywa kart przeglądarki. Proces pomocniczy Codexa może pozostać aktywny w tle,
a najnowsza sesja może różnić się od otwartej karty. Użyj wtedy menu pierwszeństwa.
Limit to ostatni odczyt narzędzia. Codex może dopisywać dane bez zmiany daty
modyfikacji pliku. AstraRPC sprawdza też długość logu i porównuje czas odczytów
limitu z sesji tego samego konta, w tym z zadań pomocniczych. Bez identyfikatora
konta korzysta tylko z odczytu wybranej sesji. Wynik znika po czasie resetu.
Gdy Codex nie zapisuje nowych danych, procent może odbiegać od panelu konta. W Claude Code
potrzebna jest sesja przekazująca dane do statusLine. Może być konieczne ponowne
otwarcie CLI. Sesje Desktop mogą nie uruchamiać tego mechanizmu.

## Instalacja ze źródeł

Potrzebne są Windows, PowerShell 7, .NET 10 SDK z Windows Desktop oraz działający
Discord Desktop. Zamknij poprzednią instancję AstraRPC przed aktualizacją.

```powershell
./Install.ps1
```

Skrypt kompiluje program z lokalnych pakietów SDK, uruchamia testy, kopiuje pliki
do %LOCALAPPDATA%\AstraRPC, ustawia autostart w HKCU\Software\Microsoft\Windows\CurrentVersion\Run
i uruchamia program. Jeśli istnieje ~/.claude/settings.json bez statusLine, dodaje polecenie
AstraRPC.exe --claude i zapisuje kopię obok oryginału. Parametr -SkipClaude pomija ten krok.
Istniejąca konfiguracja statusLine ma pierwszeństwo.

Diagnostyka po kompilacji, bez wysyłania aktywności:

```powershell
dotnet bin/local/AstraRPC.dll --test
dotnet bin/local/AstraRPC.dll --check
```

## Dane i identyfikatory

AstraRPC przetwarza fragmenty lokalnych logów sesji w pamięci. Do Discorda przekazuje
nazwę narzędzia, dostępny model, procent, czas startu aktywności i opcjonalnie nazwę projektu.
Nie wysyła treści rozmów ani pełnych ścieżek. W katalogu instalacji przechowuje stan połączenia,
ustawienie widoczności oraz lokalne pliki JSON z modelem i limitem Claude według identyfikatora sesji.

Publiczne identyfikatory z [discord-coding-status](https://github.com/howznguyen/discord-coding-status),
[Cursor RPC](https://github.com/ZVatnikV/cursor-discord-rpc),
[Antigravity RPC](https://github.com/SatriaBaktiWijaya/antigravity-discord-rpc)
i [PreMiD](https://premid.app/library/chatgpt) są zapisane w Sessions.cs.
Nazwy i dostępność tych aplikacji zależą od ich właścicieli.
Program implementuje [Discord RPC](https://docs.discord.com/developers/topics/rpc) bez zewnętrznych bibliotek.

Aby odinstalować na Windows, wyłącz autostart w menu, zakończ AstraRPC, usuń wpis statusLine
wskazujący na AstraRPC z ustawień Claude, następnie usuń katalog instalacji.
Nie przywracaj całej kopii ustawień, jeśli od czasu instalacji zmieniłeś inne opcje.
