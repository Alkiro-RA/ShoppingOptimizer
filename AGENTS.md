# AGENTS.md – instrukcje dla Codexa

## 1. Najpierw poznaj projekt

Przed wykonaniem jakiegokolwiek zadania dotyczącego ShoppingOptimizer przeczytaj:

1. `REQUIREMENTS.md` – zakres i wymagania.
2. `SPECIFICATION.md` – model danych, reguły biznesowe, architektura i przepływy.
3. `design/mockups/README.md` oraz odpowiednie pliki z `design/mockups/` – referencje interfejsu.

Jeżeli dokumenty są ze sobą sprzeczne, nie zgaduj. Wskaż sprzeczność i poproś właściciela projektu o decyzję. Decyzje jawnie zatwierdzone w rozmowie i odzwierciedlone w dokumentacji mają pierwszeństwo przed przykładowymi danymi z makiet.

## 2. Sposób pracy

- Pracuj iteracyjnie, małymi, weryfikowalnymi zadaniami.
- Przed zmianami przeanalizuj istniejącą strukturę repozytorium i aktualny stan Git.
- Nie generuj całej aplikacji jednym dużym poleceniem.
- Dla większego zadania najpierw przedstaw krótki plan, pliki, które zamierzasz zmienić, oraz sposób weryfikacji.
- Po implementacji uruchom odpowiednie testy i build; podaj dokładnie, co zostało uruchomione i jaki był wynik.
- Nie usuwaj ani nie nadpisuj istniejących plików użytkownika bez wyraźnej potrzeby i poinformowania o tym.
- Nie wykonuj commitów ani pushy bez polecenia użytkownika.
- Nie dodawaj nowych funkcjonalności tylko dlatego, że wydają się przydatne.

## 3. Zasady architektury

- Stosuj modularny monolit i podział projektów opisany w `SPECIFICATION.md`.
- Nie wprowadzaj mikroserwisów, zewnętrznego brokera wiadomości ani dodatkowej infrastruktury bez decyzji właściciela projektu.
- `ShoppingOptimizer.Optimization` ma pozostać niezależnym modułem obliczeniowym. Nie może odczytywać bazy, obsługiwać HTTP, wysyłać e-maili ani znać Razor Pages/Identity.
- Nie umieszczaj logiki biznesowej w widokach Razor ani w kodzie JavaScript.
- Nie umieszczaj zapytań EF Core bezpośrednio w warstwie prezentacji.
- Utrzymuj kierunek zależności i unikaj cyklicznych referencji.
- Nie twórz encji/tabel `ShoppingCart`, `ShoppingCartItem`, trwałej historii wyników ani trwałej kolejki optymalizacji. Koszyk jest w `localStorage`, a zadania/wyniki w pamięci procesu.

## 4. Zasady danych i bezpieczeństwa

- Nie dodawaj pola `Availability` do `Offer`; dostępność wynika z `StockQuantity`.
- Używaj typów dziesiętnych dla pieniędzy, a nie `float`/`double`.
- Ilości i stany magazynowe są nieujemnymi liczbami całkowitymi; ilość pozycji koszyka jest co najmniej 1.
- `ProductCode`, `StoreCode`, `CategoryCode` i `RuleCode` są stabilnymi kodami tekstowymi; nie identyfikuj rekordów po nazwach.
- Oferta jest unikalna dla pary produkt–sklep.
- Reguły dostawy mają własne wewnętrzne ID. Nie dodawaj ograniczeń uniemożliwiających posiadanie reguł o identycznych warunkach, priorytecie lub koszcie.
- Priorytet reguły: większa liczba oznacza wyższy priorytet. Remisy rozstrzygaj kolejno kosztem rosnąco, a następnie wewnętrznym ID rosnąco.
- Zawsze ponownie waliduj na serwerze dane koszyka i pobieraj ceny/stany/reguły z bazy. Dane z `localStorage` są niezaufane.
- Zadania muszą być powiązane z użytkownikiem, który je uruchomił. Użytkownik nie może odczytać wyniku cudzego zadania przez zmianę identyfikatora.
- Nie zapisuj sekretów, haseł ani danych dostępowych w kodzie lub śledzonych plikach konfiguracyjnych.
- Nie implementuj odzyskiwania hasła ani zarządzania kontami administratorów.

## 5. Najważniejsza blokada: algorytm optymalizacyjny

Wymagane jest dokładne globalne optimum. Nie zastępuj go algorytmem zachłannym, heurystyką ani rozwiązaniem przybliżonym.

**Przed implementacją algorytmu przygotuj osobny projekt rozwiązania i przedstaw go do akceptacji.** Projekt powinien zawierać:

- formalizację danych wejściowych, ograniczeń i funkcji celu;
- co najmniej sensowne rozważane podejścia do rozwiązania problemu;
- uzasadnienie, dlaczego proponowany algorytm gwarantuje globalne optimum;
- analizę złożoności i przewidywane ograniczenia;
- plan testów, w tym małe przykłady porównywane z metodą wyczerpującą;
- sposób pomiaru czasu wykonania.

Nie implementuj wybranego algorytmu, dopóki właściciel projektu nie zaakceptuje projektu algorytmu.

Wynik porównuj leksykograficznie:

1. minimalny całkowity koszt produktów i dostaw;
2. przy identycznym koszcie – minimalna liczba sklepów.
3. przy remisie – leksykograficznie najmniejsza lista wewnętrznych ID użytych sklepów, uporządkowana rosnąco.

Dla każdego użytego sklepu wybierana jest dokładnie jedna aktywna, pasująca reguła dostawy według priorytetu malejąco, kosztu rosnąco, a następnie ID rosnąco.

## 6. Koszyk i zadania asynchroniczne

- `localStorage` przechowuje tylko identyfikatory produktów i ilości (oraz techniczne metadane koszyka, jeśli potrzebne).
- Po kliknięciu optymalizacji przeglądarka wysyła koszyk do serwera.
- Serwer waliduje koszyk i tworzy autorytatywny snapshot z bazy.
- Długie zadanie nie może utrzymywać jednego żądania HTTP przez cały czas obliczeń.
- Zastosuj zadanie w tle i wzorzec `HTTP 202 Accepted` + identyfikator zadania + endpoint odczytu statusu/wyniku.
- Implementacja kolejki i wyników jest tymczasowa i pamięciowa. Nie obiecuj przetrwania restartu procesu.
- Wyniki zadań pozostają w pamięci procesu do restartu lub zakończenia procesu. Ponawiaj nieudaną wysyłkę e-maila maksymalnie trzy razy, co 5 minut.

## 7. Import

- Import obejmuje jeden skoroszyt `.xlsx` z arkuszami opisanymi w `SPECIFICATION.md`.
- Tryb importu to upsert po stabilnych kodach.
- Brak rekordu w skoroszycie nie oznacza usunięcia ani wyzerowania rekordu w bazie.
- Jawny stan `0` aktualizuje stan oferty do zera, ale nie usuwa oferty.
- Import musi walidować dane przed zapisem i używać transakcji.
- Nie wybieraj płatnej biblioteki XLSX bez przedstawienia licencji i uzyskania zgody.

## 8. UI i makiety

- Docelowy frontend: ASP.NET Core Razor Pages, HTML, CSS i JavaScript.
- Język interfejsu: polski.
- Użyj `design/mockups/` jako wzorca układu i interakcji.
- Nie dodawaj Reacta, Angulara ani dużego frameworka frontendowego bez wyraźnej decyzji.
- W panelu reguł dostawy zachowaj grupowanie reguł według sklepu i modal edycji. Nie dodawaj przycisku ręcznego tworzenia reguł ani osobnego przycisku „Dezaktywuj”; aktywność jest edytowana w formularzu reguły.
- Makiety są demonstracyjne. Nie traktuj ich przykładowych cen, sklepów, produktów ani ID jako danych produkcyjnych.

## 9. Testy i jakość

- Framework testowy: xUnit.
- Priorytetem są testy silnika optymalizacyjnego i reguł dostawy.
- Dla małych problemów użyj niezależnego, prostego oracle/brute-force w testach do weryfikowania wyników dokładnego algorytmu.
- Dodaj testy walidacji ilości/stanu, wyboru reguły dostawy, upsert importu, braku usuwania rekordów nieobecnych w imporcie oraz izolacji dostępu do zadań.
- Nie testuj wyłącznie implementacji przez mockowanie wszystkiego; najważniejsze reguły powinny mieć testy rzeczywistego zachowania.
- Nie dodawaj `TODO`, atrap ani przykładowego wyniku jako substytutu funkcjonalności bez wyraźnego oznaczenia.

## 10. Raportowanie postępu

Po każdym zadaniu podaj:

1. Co zostało zmienione.
2. Jakie decyzje techniczne podjęto.
3. Jakie testy/build zostały wykonane i ich wynik.
4. Co pozostaje nierozstrzygnięte lub wymaga decyzji właściciela projektu.

Nie twierdź, że funkcjonalność działa, jeżeli została tylko wygenerowana, ale nie została uruchomiona i zweryfikowana.
