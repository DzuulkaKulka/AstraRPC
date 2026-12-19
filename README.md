# AstraRPC

Aplikacja dla Windows, która ustawia Discord Rich Presence przez lokalne połączenie IPC.
Działa w zasobniku systemowym. Nie wymaga bota, tokenu użytkownika ani wtyczki do Discorda.

## Obsługa

Kliknij prawym przyciskiem fioletową gwiazdkę obok zegara, aby zobaczyć podgląd.
**Pokaż nazwę projektu** jest domyślnie wyłączone. Włączenie zapisuje wybór między uruchomieniami.
**Pierwszeństwo** pozwala wskazać aplikację do następnego restartu.
**Pokaż oba • Codex i Claude Code** zapamiętuje wybór i pozwala wysyłać dwie
aktywności przez osobne połączenia Discord RPC. Dla każdej aplikacji wybiera jedną
sesję. Jeśli zamkniesz jedną z nich, druga pozostaje aktywna. Ręczne nadanie
pierwszeństwa innej otwartej aplikacji wyświetla ją samą.
Wskaźnik „przyjęto 2/2” oznacza, że lokalny klient potwierdził oba zgłoszenia.
Discord może pokazać tylko jedną aktywność w skróconym widoku profilu.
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
Limit to ostatni odczyt narzędzia. Wynik znika po czasie resetu. W Claude Code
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
