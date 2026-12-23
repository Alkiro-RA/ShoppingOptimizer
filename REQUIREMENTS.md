# ShoppingOptimizer – wymagania systemowe

**Nazwa:** System optymalizacji zakupów wieloprzedmiotowych (ShoppingOptimizer)  
**Rodzaj aplikacji:** aplikacja webowa  
**Status dokumentu:** wersja bazowa uzgodniona z właścicielem projektu

## 1. Cel systemu

System ma wyznaczać najtańszy sposób realizacji koszyka obejmującego wiele produktów i wiele sklepów. Ten sam produkt może być oferowany przez kilka sklepów. Optymalizator może rozdzielić zamawianą ilość jednego produktu pomiędzy kilka sklepów, z uwzględnieniem ceny jednostkowej, dostępnego stanu magazynowego oraz reguł dostawy poszczególnych sklepów.

Głównym kryterium jest minimalizacja całkowitego kosztu produktów i dostaw. Jeżeli kilka rozwiązań ma identyczny całkowity koszt, preferowane jest rozwiązanie wykorzystujące mniejszą liczbę sklepów.

System będzie aplikacją webową dostępną z poziomu przeglądarki. Aplikacja mobilna nie jest częścią projektu.

## 2. Role i dostęp

System rozróżnia dwie role:

- `User` – kupujący.
- `Administrator` – osoba zarządzająca danymi i konfiguracją aplikacji.

Role mają rozłączne zakresy funkcjonalne. Administrator nie korzysta z funkcjonalności zakupowych, a zwykły użytkownik nie ma dostępu do funkcji administracyjnych.

### 2.1. Dostęp niezalogowany

- Niezalogowany odwiedzający może przeglądać i wyszukiwać produkty w publicznym katalogu.
- Koszyk, jego modyfikowanie i uruchamianie optymalizacji wymagają zalogowania.

### 2.2. Użytkownik (`User`)

- Może zarejestrować konto za pomocą adresu e-mail i hasła.
- Może zalogować się i wylogować.
- Może przeglądać oraz wyszukiwać produkty i przeglądać kategorie.
- Może dodawać produkty do koszyka, zmieniać ich ilości i usuwać pozycje.
- Może uruchamiać optymalizację i przeglądać jej wynik.
- Otrzymuje wynik e-mailem, jeżeli rzeczywisty czas wykonania algorytmu przekroczył skonfigurowany próg.
- Nie może edytować katalogu, ofert, sklepów, reguł dostawy ani ustawień aplikacji.

### 2.3. Administrator (`Administrator`)

- Konto administratora jest tworzone podczas początkowej konfiguracji aplikacji przez mechanizm inicjalizacji/seedowania.
- Dane pierwszego administratora muszą pochodzić z bezpiecznej konfiguracji środowiska lub mechanizmu sekretów; nie mogą być wpisane na stałe do repozytorium.
- Nie ma publicznej rejestracji administratorów.
- Zarządzanie kontami administratorów nie należy do zakresu projektu.
- Administrator może przeglądać panel administracyjny.
- Może edytować cenę i stan magazynowy istniejących ofert produktów w sklepach.
- Może zarządzać istniejącymi regułami dostawy, w tym ich warunkami, kosztem, priorytetem i aktywnością.
- Może wykonywać import danych z pliku Excel.
- Może zmieniać parametr czasu `n`, po którego przekroczeniu wynik ma być wysłany e-mailem.
- Nie może korzystać z koszyka ani uruchamiać zakupowej optymalizacji.
- Ręczne dodawanie nowych produktów, sklepów, ofert i reguł dostawy nie jest dostępne. Nowe rekordy tego rodzaju pochodzą z importu.

### 2.4. Uwierzytelnianie i autoryzacja

- Uwierzytelnianie (`authentication`) odpowiada za potwierdzenie tożsamości użytkownika, np. przez e-mail i hasło.
- Autoryzacja (`authorization`) odpowiada za sprawdzenie, czy użytkownik posiada rolę uprawnioną do danej operacji.
- Do obsługi kont, haseł, sesji i ról należy wykorzystać ASP.NET Core Identity.
- Funkcja odzyskiwania/resetowania zapomnianego hasła nie należy do zakresu projektu.

## 3. Wymagania funkcjonalne

### 3.1. Katalog produktów

| ID | Wymaganie |
|---|---|
| FR-001 | System udostępnia publiczny katalog produktów bez konieczności logowania. |
| FR-002 | Produkty są pogrupowane w kategorie. |
| FR-003 | Użytkownik może wyszukiwać produkty w katalogu. |
| FR-004 | Ten sam produkt oferowany przez różne sklepy jest reprezentowany jako jeden produkt katalogowy, identyfikowany wspólnym kodem, np. kodem kreskowym. |
| FR-005 | Oferty sklepów dla tego samego produktu przechowują własne ceny i stany magazynowe. |
| FR-006 | Produkt, którego wszystkie oferty mają stan magazynowy równy zero, pozostaje w katalogu, ale nie może zostać dodany do koszyka. System wyświetla komunikat informujący o braku oferty/dostępności. |
| FR-007 | Katalog jest stronicowany po stronie serwera. Jedna strona zawiera dokładnie 16 produktów; filtrowanie tekstowe i kategorii odbywa się w bazie przed pobraniem strony. Produkty są sortowane rosnąco po nazwie, a następnie kodzie produktu. Widok pokazuje poprzednią/następną stronę, numer strony oraz liczbę pasujących produktów. |

### 3.2. Koszyk

| ID | Wymaganie |
|---|---|
| FR-010 | Koszyk jest dostępny dla zalogowanego użytkownika. |
| FR-011 | Użytkownik może dodawać produkty do koszyka. Po dodaniu widzi krótki, nieblokujący komunikat potwierdzający produkt i ilość. |
| FR-012 | Minimalna ilość produktu w istniejącej pozycji koszyka wynosi 1 sztukę. |
| FR-013 | Użytkownik może zmieniać ilość produktu, usuwać pojedynczą pozycję oraz wyczyścić cały koszyk jednym przyciskiem. |
| FR-014 | Żądana ilość produktu nie może przekraczać sumy dostępnych stanów magazynowych jego ofert we wszystkich sklepach. |
| FR-015 | Przy próbie ustawienia ilości większej niż dostępna system wyświetla komunikat i zachowuje ostatnią poprawną ilość. |
| FR-016 | Koszyk jest przechowywany po stronie przeglądarki w `localStorage`, w osobnym zakresie dla każdego zalogowanego użytkownika; nie jest trwale przechowywany w PostgreSQL. |
| FR-017 | W `localStorage` przechowywane są identyfikatory produktów oraz ilości, a nie autorytatywne ceny lub stany magazynowe. |
| FR-018 | Serwer ponownie weryfikuje zawartość koszyka, ceny, dostępność i ilości przed rozpoczęciem optymalizacji. |
| FR-019 | Koszyk domyślnie pokazuje rozwinięte pozycje z nazwą produktu, orientacyjną średnią ceną za sztukę, ilością i wartością pozycji. Serwer wyznacza szacunek na podstawie najtańszych ofert wystarczających do pokrycia ilości z uwzględnieniem stanów magazynowych. |
| FR-019a | Przed optymalizacją koszyk pokazuje pesymistyczny szacunek dostawy: dla każdego sklepu wykorzystanego w referencyjnym przydziale produktów serwer dolicza najwyższy koszt spośród jego aktywnych reguł. Szacunek nie jest wynikiem optymalizacji ani gwarantowaną ceną końcową. |

### 3.3. Optymalizacja zakupów

| ID | Wymaganie |
|---|---|
| FR-020 | System wyznacza podział produktów i ich ilości pomiędzy sklepy, minimalizując całkowity koszt produktów i dostaw. |
| FR-021 | Ilość jednego produktu może zostać podzielona pomiędzy wiele sklepów. |
| FR-022 | Dla każdej oferty obowiązuje ograniczenie maksymalnej przydzielonej ilości wynikające ze stanu magazynowego tej oferty. |
| FR-023 | Cała ilość każdego produktu z koszyka musi zostać przydzielona. Częściowa realizacja koszyka nie jest dopuszczalnym wynikiem. |
| FR-024 | Optymalizator musi znaleźć globalne minimum, a nie rozwiązanie przybliżone. |
| FR-025 | Pierwszym kryterium optymalizacji jest najniższy całkowity koszt: suma kosztów produktów i dostaw. |
| FR-026 | Jeżeli kilka rozwiązań ma identyczny całkowity koszt, drugim kryterium jest najmniejsza liczba wykorzystanych sklepów. Przy remisie wybierany jest wariant z leksykograficznie najmniejszą listą wewnętrznych ID użytych sklepów, uporządkowaną rosnąco. |
| FR-027 | Algorytm uwzględnia reguły dostawy oceniane osobno dla każdego sklepu na podstawie produktów i ilości przypisanych do tego sklepu. |
| FR-028 | System mierzy rzeczywisty czas wykonania algorytmu i prezentuje go w sekundach. |
| FR-029 | Wynik zawiera przypisanie produktów i ilości do sklepów, wartość produktów w każdym sklepie, wybraną regułę i koszt dostawy każdego sklepu, liczbę wykorzystanych sklepów, łączny koszt oraz czas obliczeń. |
| FR-030 | Serwer nie ufa danym cenowym, stanom magazynowym ani innym wartościom obliczeniowym przesłanym przez przeglądarkę. Dane do optymalizacji pobiera z bazy danych. |

### 3.4. Reguły dostawy

| ID | Wymaganie |
|---|---|
| FR-040 | Jeden sklep może posiadać wiele reguł dostawy. |
| FR-041 | Reguła dostawy określa koszt dostawy, priorytet, aktywność oraz warunek zastosowania. |
| FR-042 | System obsługuje warunki: `Always`, `StoreOrderValue` i `CategoryOrderValue`. |
| FR-043 | `StoreOrderValue` oznacza wartość produktów przypisanych do danego sklepu. |
| FR-044 | `CategoryOrderValue` oznacza wyłącznie wartość produktów wskazanej kategorii przypisanych do danego sklepu. Wartości tej kategorii z innych sklepów nie są sumowane. |
| FR-045 | Dla jednego sklepu w ramach danego wariantu zakupów stosowana jest dokładnie jedna reguła dostawy. Koszty reguł nie sumują się. |
| FR-046 | Spośród aktywnych reguł spełniających warunki wybierana jest reguła o najwyższym priorytecie numerycznym. |
| FR-047 | Przy równym priorytecie wybierana jest reguła z niższym kosztem dostawy. |
| FR-048 | Przy równym priorytecie i koszcie wybierana jest reguła o najniższym wewnętrznym ID. |
| FR-049 | Każdy sklep musi mieć co najmniej jedną aktywną regułę `Always`, pełniącą funkcję reguły domyślnej. Reguła domyślna ma niższy priorytet niż pozostałe reguły sklepu. Import i edycja nie mogą pozostawić sklepu bez aktywnej reguły `Always` ani bez aktywnych reguł. |
| FR-050 | Reguły mogą być aktywowane/dezaktywowane i edytowane przez administratora. Nie można ręcznie tworzyć nowych reguł w panelu. Nowe reguły pochodzą z importu. |

### 3.5. Import danych

| ID | Wymaganie |
|---|---|
| FR-060 | Administrator może importować dane z jednego skoroszytu Excel w formacie `.xlsx`, zawierającego osobne arkusze dla typów danych. |
| FR-061 | Import obsługuje produkty, kategorie, sklepy, oferty oraz reguły dostawy. |
| FR-062 | Import działa w trybie upsert: rekord o znanym kluczu jest aktualizowany, a nieznany rekord jest dodawany. |
| FR-063 | Rekordy nieobecne w danym imporcie pozostają w bazie bez zmian. Brak rekordu w pliku nie oznacza usunięcia ani wyzerowania jego stanu. |
| FR-064 | Oferta z jawnym stanem magazynowym równym zero pozostaje w bazie. |
| FR-065 | Produkty i sklepy muszą być identyfikowane przez stabilne kody niezależne od nazw. Oferta jest identyfikowana kombinacją kodu produktu i kodu sklepu. |
| FR-066 | Import waliduje strukturę arkuszy, typy danych, wartości oraz spójność odwołań między arkuszami. |
| FR-067 | Błąd walidacji lub zapisu nie może pozostawić częściowo zaimportowanych, niespójnych danych. Zapis importu jest transakcyjny. |

### 3.6. Panel administratora

| ID | Wymaganie |
|---|---|
| FR-070 | Administrator może przeglądać katalog, sklepy, oferty i reguły dostawy. |
| FR-072 | Administrator może ręcznie zmieniać cenę i stan magazynowy istniejącej oferty produktu w sklepie. |
| FR-073 | Administrator może edytować istniejące reguły dostawy, w tym ich nazwę, warunek, operator, wartość, kategorię, koszt, priorytet i aktywność. |
| FR-074 | Administrator nie może ręcznie dodawać ani usuwać produktów, sklepów, ofert ani reguł dostawy. Nowe rekordy tego rodzaju pochodzą z importu; rekordy nieobecne w imporcie pozostają bez zmian. |
| FR-075 | Administrator może zmieniać próg czasu `n` używany przy podejmowaniu decyzji o wysłaniu wyniku e-mailem. |

### 3.7. Wyniki i e-mail

| ID | Wymaganie |
|---|---|
| FR-080 | Po zakończeniu optymalizacji wynik jest prezentowany w aplikacji, jeżeli użytkownik nadal ma dostęp do zadania/wyniku. |
| FR-081 | Domyślna wartość progu `n` wynosi 10 sekund. Administrator może ją zmienić, ale nie może ustawić jej poniżej 1 sekundy. |
| FR-082 | Jeżeli rzeczywisty czas wykonania algorytmu jest większy niż `n`, po zakończeniu obliczeń system dodatkowo wysyła wynik na adres e-mail konta użytkownika. Porównanie jest ścisłe: czas musi być większy niż próg. |
| FR-083 | Wiadomość e-mail zawiera rozliczenie odpowiadające wynikowi aplikacji oraz rzeczywisty czas obliczeń w sekundach. |
| FR-084 | Po pierwszej nieudanej próbie wysłania e-maila system wykonuje maksymalnie trzy ponowienia, co 5 minut. Po ostatnim niepowodzeniu błąd jest zapisywany w logach. |

## 4. Wymagania niefunkcjonalne

### 4.1. Bezpieczeństwo (`NFR-SEC`)

- `NFR-SEC-01` – system wykorzystuje uwierzytelnianie oparte na ASP.NET Core Identity.
- `NFR-SEC-02` – hasła nie są przechowywane w postaci jawnej; ich obsługę i haszowanie realizuje ASP.NET Core Identity.
- `NFR-SEC-03` – autoryzacja operacji jest oparta na rolach `User` i `Administrator`.
- `NFR-SEC-04` – dostęp do funkcji administracyjnych jest blokowany dla roli `User`.
- `NFR-SEC-05` – dostęp do funkcji zakupowych jest blokowany dla roli `Administrator`.
- `NFR-SEC-06` – dane żądania są walidowane po stronie serwera. Dane przesłane przez przeglądarkę nie są traktowane jako autorytatywne dla cen, stanów magazynowych i kosztów dostawy.
- `NFR-SEC-07` – komunikacja produkcyjna odbywa się przez HTTPS.
- `NFR-SEC-08` – aplikacja stosuje ochronę przed typowymi zagrożeniami webowymi, w tym CSRF i XSS, oraz bezpieczny sposób dostępu do bazy danych.
- `NFR-SEC-09` – sekrety, hasła i dane dostępu do usług nie mogą być przechowywane w repozytorium.

### 4.2. Wydajność (`NFR-PER`)

- `NFR-PER-01` – optymalizator znajduje globalne optimum dla dostarczonych danych wejściowych.
- `NFR-PER-02` – implementacja algorytmu powinna być możliwie wydajna, ale nie może zastępować dokładnego rozwiązania metodą przybliżoną bez osobnej decyzji właściciela projektu.
- `NFR-PER-03` – rzeczywisty czas wykonania algorytmu jest mierzony i prezentowany w sekundach.
- `NFR-PER-04` – długotrwała optymalizacja jest wykonywana asynchronicznie po stronie serwera i nie wymaga utrzymywania jednego otwartego żądania HTTP przez cały czas obliczeń.
- `NFR-PER-05` – próg e-mailowy jest sprawdzany na podstawie rzeczywistego czasu wykonania algorytmu, a nie prognozy czasu.

Nie ustalono liczbowego SLA dla czasu odpowiedzi katalogu ani maksymalnego czasu optymalizacji. Nie należy dopisywać takich wartości bez uzgodnienia.

### 4.3. Niezawodność (`NFR-REL`)

- `NFR-REL-01` – relacje i ograniczenia bazy danych muszą chronić spójność katalogu, ofert, sklepów i reguł dostawy.
- `NFR-REL-02` – wartości pieniężne nie mogą być ujemne, stany magazynowe nie mogą być ujemne, a ilości w koszyku muszą być dodatnimi liczbami całkowitymi.
- `NFR-REL-03` – import jest transakcyjny i nie może pozostawić częściowo zapisanych, niespójnych danych.
- `NFR-REL-04` – błędy aplikacji są obsługiwane i rejestrowane w logach.
- `NFR-REL-05` – wynik optymalizacji nie jest uzależniony od dalszego utrzymywania połączenia HTTP z przeglądarką.
- `NFR-REL-06` – po pierwszej nieudanej próbie wysłania wiadomości system wykonuje maksymalnie trzy ponowienia, co 5 minut; po niepowodzeniu ostatniego ponowienia błąd jest logowany.
- `NFR-REL-07` – zadania i wyniki optymalizacji są przechowywane tymczasowo w pamięci procesu. Restart/awaria serwera może spowodować ich utratę; trwałe odtwarzanie zadań po restarcie nie jest wymagane.

### 4.4. Kompatybilność (`NFR-COMP`)

- `NFR-COMP-01` – aplikacja jest dostępna z poziomu współczesnych przeglądarek internetowych.
- `NFR-COMP-02` – interfejs jest aplikacją webową opartą na Razor Pages; aplikacja mobilna natywna nie jest wymagana.

### 4.5. Utrzymywalność (`NFR-MAINT`)

- `NFR-MAINT-01` – rozwiązanie jest modularnym monolitem z logicznym podziałem na warstwy i moduły.
- `NFR-MAINT-02` – silnik optymalizacyjny jest odseparowany od interfejsu, bazy danych, importu i poczty.
- `NFR-MAINT-03` – implementacja istotnych reguł biznesowych i algorytmu jest pokryta testami automatycznymi.
- `NFR-MAINT-04` – rozwiązanie powinno być czytelne i możliwe do rozwijania bez niepotrzebnego wprowadzania mikroserwisów lub nadmiernej liczby abstrakcji.

## 5. Poza zakresem

- Natywna aplikacja mobilna.
- Płatności, składanie rzeczywistych zamówień i integracja z systemami sklepów.
- Automatyczne pobieranie cen ze stron sklepów.
- Ręczne dodawanie nowych produktów, sklepów, ofert i reguł dostawy przez administratora.
- Zarządzanie kontami administratorów z poziomu panelu.
- Odzyskiwanie/resetowanie zapomnianego hasła.
- Trwała historia koszyków i wyników optymalizacji w PostgreSQL.
- Trwała kolejka zadań i automatyczne odtwarzanie zadań po restarcie serwera.
- Optymalizacja środowiskowa, np. śladu węglowego dostaw.
- Rozwiązanie przybliżone, jeżeli nie gwarantuje globalnego optimum.
