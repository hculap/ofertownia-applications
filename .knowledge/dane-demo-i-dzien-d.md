# Dane demo i dzień D

Notatka z 2026-11-06, po pierwszym uruchomieniu obrazu na wspólnym środowisku demo.

- `seed/applications-seed.json` jest kopią pliku z `ofertownia-platform` (`seed/out/`). Nie poprawiamy go
  ręcznie, tylko kopiujemy nową wersję.
- Daty w pliku mają postać `D<±dni>T<GG>:<MM>`, czyli dzień D o północy UTC plus przesunięcie.
  Dzień D podajemy przy starcie: `Seed__DataDay=yyyy-MM-dd`, ten sam co w pozostałych usługach.
  Bez niego, przy `Seed__Enabled=true`, usługa nie wystartuje.
- Ładowanie działa tylko na pustej bazie (brak wierszy w `applications`) i w jednej transakcji.
- Identyfikatory aplikacji z pliku (30001–31080) są wstawiane wprost. Nowe aplikacje dostają
  identyfikatory od 50001. Ogłoszenia (101–140), pracodawcy i kandydaci (2001–2150) w pliku zgadzają się
  z danymi demo usług ogłoszeń i kandydatów.
- Plik nie ma `updated_at`. Przy ładowaniu bierzemy najpóźniejszą z dat: złożenia, pierwszego otwarcia
  i ostatniej zmiany etapu.
- Wyświetlenia formularza (ok. 3 tys. wierszy) idą przez `COPY … (format binary)`. Start na pustej
  bazie, z migracjami i danymi, trwa około dwóch sekund.
