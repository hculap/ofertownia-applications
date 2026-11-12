# Etapy aplikacji i zdarzenia

Notatka z 2026-10-21, po dodaniu zmiany etapu, otwarcia i oceny aplikacji.

- Etapy: `new`, `in_review`, `interview`, `offer`, `hired`, `rejected` (`ApplicationStage`). Nowa aplikacja
  ma zawsze `new`. Pracodawca może ustawić dowolny z tych etapów, np. wrócić z `rejected` do `in_review`.
- `PUT /employer/applications/{id}/stage` blokuje wiersz aplikacji (`select … for update`) i w jednej
  transakcji zmienia etap, `updated_at` i dopisuje wiersz do `stage_changes` (etap przed i po, osoba
  z `X-Demo-User-Id`, czas z `TimeProvider`).
- Etap taki sam jak obecny: odpowiedź 200 z `changed: false`, bez wiersza w historii i bez zdarzenia.
- Zdarzenia (`ApplicationSubmitted`, `ApplicationStageChanged`) wysyłamy po zatwierdzeniu transakcji,
  więc zdarzenie zawsze opisuje zapisany stan.
- Aplikacja trzyma `employer_id` skopiowany z ogłoszenia w chwili złożenia. Dzięki temu szczegóły, ocena,
  otwarcie i zmiana etapu sprawdzają właściciela w tym samym zapytaniu, bez pytania usługi ogłoszeń.
  Lista aplikacji ogłoszenia sprawdza właściciela przez `GET /internal/offers/{id}`.
- Aplikacja albo ogłoszenie innego pracodawcy daje 404 z tym samym komunikatem co nieistniejące.
