# AstraRPC

Projekt został w 100% stworzony z GPT-6.3 Astra w [Codex](https://github.com/codex).

Aplikacja dla Windows, która ustawia Discord Rich Presence przez lokalne połączenie IPC.
Działa w zasobniku systemowym. Nie wymaga bota, tokenu użytkownika ani wtyczki do Discorda.

## Najprostsza instalacja z pomocą AI

Uruchom Discorda na Windowsie. Skopiuj cały blok poniżej i wklej go do asystenta AI,
który może uruchamiać polecenia na Twoim komputerze, np. Codexa lub Claude Code.
Link do projektu jest już w treści. Nie musisz samodzielnie uruchamiać skryptów.

```text
Zainstaluj i uruchom na moim komputerze z Windows aplikację AstraRPC z repozytorium
https://github.com/DzuulkaKulka/AstraRPC

Pobierz projekt, przeczytaj README i sprawdź kod oraz skrypt przed uruchomieniem.
Sprawdź wymagania i pomóż mi doinstalować brakujące narzędzia z oficjalnych źródeł.
Wykonaj instalację zgodnie z README. Włącz autostart i ukryj nazwę projektu.
Sprawdź, czy AstraRPC działa i czy Discord przyjął aktywność.
Na koniec powiedz mi, jak otworzyć ustawienia obok zegara.
```

Wolisz zrobić to samodzielnie? Przejdź do [instalacji ze źródeł](#instalacja-ze-źródeł).

## Obsługa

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

Aby odinstalować, wyłącz autostart w menu, zakończ AstraRPC, usuń wpis statusLine
wskazujący na AstraRPC z ustawień Claude, następnie usuń katalog instalacji.
Nie przywracaj całej kopii ustawień, jeśli od czasu instalacji zmieniłeś inne opcje.
