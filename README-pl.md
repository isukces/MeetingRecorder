# MeetingRecorder

[English](README.md) | Polski

MeetingRecorder to lekka aplikacja desktopowa dla Windows, służąca do nagrywania dźwięku podczas spotkań online, wideokonferencji i rozmów głosowych (Microsoft Teams, Discord, Zoom, Google Meet i podobne). Nagrywa mikrofon i/lub wyjście systemowe przez WASAPI i zapisuje jeden plik — bez integracji z API komunikatorów.

![Główne okno MeetingRecorder](Doc/main-screen.png)

## Czym ten program nie jest

To wyłącznie rejestrator audio, a nie aplikacja do wideokonferencji:

- Nie nagrywa obrazu ani ekranu — przechwytuje tylko dźwięk z mikrofonu i/lub wyjścia systemowego.
- Nie jest komunikatorem: nie wykonuje połączeń, nie dołącza do spotkań i nimi nie steruje, nie przesyła wiadomości.
- Nie przetwarza nagranego dźwięku — nie usuwa szumów, nie rozdziela głosów uczestników, nie tworzy transkrypcji.
- Transkrypcja mowy (zamiana na tekst) nie jest jeszcze zaimplementowana. Może pojawić się w przyszłej wersji, ale termin nie jest jeszcze ustalony. Program potrafi jedynie uruchomić wybrane przez Ciebie narzędzie zewnętrzne z nagranym plikiem.
- Nie obchodzi żadnych zabezpieczeń nagrywanej aplikacji — zapisuje wyłącznie to, co Windows udostępnia przez WASAPI.

Jeżeli Twój komunikator ma wbudowany rejestrator (np. Discord czy Teams), użyj go. MeetingRecorder powstał na potrzeby sytuacji, w których używane narzędzie takiej funkcji nie ma albo wolisz nagrywać niezależnie, w osobnej aplikacji.

## Funkcje

- Dwa niezależne źródła: **Mikrofon** (przechwytywanie WASAPI) i **Dźwięk systemowy** (WASAPI loopback).
- Każde źródło można wyłączyć (`None`), wyciszyć oraz regulować niezależnym suwakiem wzmocnienia.
- Wskaźniki poziomu w dBFS (−60…0 dBFS) z podświetleniem zielonym / żółtym / czerwonym, działające także przed rozpoczęciem nagrywania.
- Sterowanie: Record, Pause, Resume, Stop, wraz z czasem trwania i wskaźnikiem stanu nagrywania.
- Formaty wyjściowe: **WAV** (PCM 16-bit, 48 kHz, stereo) oraz **MP3** (enkoder Windows Media Foundation, 192 kbit/s).
- Tryby trasowania: mikrofon w kanale lewym i dźwięk systemowy w prawym albo miks mono z ochroną przed przesterowaniem.
- Automatyczne nazewnictwo plików: `Meeting_yyyy-MM-dd_HH-mm-ss.<ext>`.
- Po zakończeniu nagrywania pojawia się okno z pytaniem, co zrobić z zapisanym plikiem: pokazać go w menedżerze plików albo uruchomić skonfigurowany program zewnętrzny ze ścieżką pliku audio.
- Programy zewnętrzne konfiguruje się w interfejsie (ustawienia nagrywania → **Edytuj…**): przyjazna etykieta, plik wykonywalny i opcjonalne argumenty. Pełna ścieżka pliku audio jest zawsze przekazywana jako pierwszy argument, a symbol `%1` w szablonie argumentów oznacza tę ścieżkę.
- To samo okno można otworzyć później z panelu pliku wyjściowego, dla ostatniego nagrania.
- Ustawienia (urządzenia, katalog docelowy, format, wzmocnienie, stan wyciszenia, programy zewnętrzne, geometria okna) zapisywane jako JSON w `%LocalAppData%\MeetingRecorder\`.
- Nagrywanie strumieniowe do pliku — zużycie pamięci nie rośnie wraz z długością nagrania.

## Wymagania

- Windows 10 / 11 (x64)
- .NET 10 SDK (patrz `global.json`)
- Format MP3 wymaga enkodera MP3 Windows Media Foundation; gdy jest niedostępny, użyj WAV.

## Budowanie

```powershell
dotnet build App/MeetingRecorder.sln
```

Publikacja samowystarczalnej wersji Windows x64:

```powershell
dotnet publish App/MeetingRecorder/MeetingRecorder.csproj -c Release -r win-x64 --self-contained true
```

## Testy

Projekt testowy korzysta z xunit.v3 i uruchamia się jako runner in-process:

```powershell
dotnet run --project App/tests/MeetingRecorder.Tests/MeetingRecorder.Tests.csproj
```

## Instalator

Instalator budowany jest narzędziem [Inno Setup 6](https://jrsoftware.org/isinfo.php). Najpierw opublikuj aplikację, a następnie skompiluj skrypt:

```powershell
dotnet publish App/MeetingRecorder/MeetingRecorder.csproj -c Release -r win-x64 --self-contained true
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" Install\MeetingRecorder.iss
```

Plik instalatora trafia do `Install/Out/MeetingRecorder-Setup-<wersja>.exe`.

## Automatyczny release

[Workflow Release](.github/workflows/release.yml) uruchamia się na GitHub Actions: przywraca zależności, buduje i testuje rozwiązanie, publikuje wersję self-contained, kompiluje instalator Inno Setup i publikuje go jako release na GitHubie.

- Wypchnij tag, aby wywołać release: `git tag v1.26.1128.1 && git push origin v1.26.1128.1`
- Albo uruchom workflow ręcznie z zakładki **Actions** (`workflow_dispatch`) i podaj tag.

## Struktura projektu

- `App/MeetingRecorder` — aplikacja WPF (MVVM): przechwytywanie audio, miksowanie, wskaźniki poziomu, zapis plików, ustawienia.
- `App/tests/MeetingRecorder.Tests` — testy jednostkowe routera audio, kolejki próbek, zapisywacza plików, maszyny stanów nagrywania i ustawień.

## Licencja

MIT — zobacz [`LICENSE`](LICENSE).

Copyright © Internet Sukces Piotr Stęclik.

Projekt został w całości napisany przez sztuczną inteligencję, z użyciem agenta **Roo Code** oraz modeli **SOL** i **minimax-m3.1-flash**. Nie zawiera kodu pisanego ludzką ręką — człowiek awansował z autora kodu na recenzenta cudzych halucynacji.
