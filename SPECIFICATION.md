# ShoppingOptimizer – specyfikacja funkcjonalna i techniczna

**Status:** bazowa specyfikacja uzgodniona; elementy wymagające dalszej decyzji są oznaczone jako otwarte.  
**Dokument nadrzędny dla implementacji:** `REQUIREMENTS.md` opisuje wymagania, a ten dokument opisuje proponowany model, przepływy i architekturę.

## 1. Zasady ogólne

1. Jedna aplikacja webowa, wdrażana jako modularny monolit.
2. Jeden wspólny katalog produktu. Sklepy posiadają oferty tego produktu, a nie osobne kopie produktu.
3. Optymalizator otrzymuje dane wejściowe niezależne od bazy danych i zwraca kompletne rozliczenie.
4. Dane koszyka są przechowywane w `localStorage`; zadania i wyniki optymalizacji są przechowywane tymczasowo w pamięci serwera.
5. Dane cenowe, magazynowe i reguły dostawy pobrane przez serwer z PostgreSQL są autorytatywne.
6. Makiety w `design/mockups/` są referencją wyglądu i przepływu ekranów, a nie produkcyjnym kodem aplikacji.

### 1.1. Katalog i paginacja

- Serwer zwraca maksymalnie 16 produktów na żądanie strony katalogu.
- Wyszukiwanie i filtr kategorii są składane do zapytania bazodanowego przed `Skip`/`Take`.
- Kolejność jest deterministyczna: `Name` rosnąco, następnie `ProductCode` rosnąco.
- Serwer zwraca liczbę produktów pasujących do filtrów i liczbę stron; strona poza zakresem jest ograniczana do ostatniej strony, a pusty wynik ma stronę 1 z 1.
- Formularz filtra rozpoczyna na stronie 1, a linki paginacji zachowują wyszukiwanie i kategorię. Numer strony jest przekazywany parametrem `pageNumber`.
- Podgląd koszyka wysyła do serwera identyfikatory produktów i ilości; serwer pobiera aktualne dane ofert i reguł tylko dla tych pozycji.

## 2. Model domenowy i dane

### 2.1. Product

Proponowane pola:

| Pole | Znaczenie |
|---|---|
| `Id` | Wewnętrzny klucz główny bazy danych. |
| `ProductCode` | Stabilny, unikalny kod zewnętrzny, np. kod kreskowy; przechowywać jako tekst, aby zachować zera wiodące. |
| `Name` | Nazwa produktu. |
| `CategoryId` | Kategoria produktu. |

Ten sam produkt dostępny w wielu sklepach występuje w bazie tylko raz i jest identyfikowany wspólnym kodem.

### 2.2. Category

Proponowane pola: `Id`, `CategoryCode` (stabilny kod zewnętrzny), `Name`.

### 2.3. Store

Proponowane pola: `Id`, `StoreCode` (stabilny kod zewnętrzny), `Name` oraz ewentualne podstawowe dane opisowe potrzebne w panelu.

`StoreCode` nie może być zastępowany nazwą sklepu. Zmiana nazwy nie może utworzyć drugiego rekordu tego samego sklepu.

### 2.4. Offer

Oferta łączy jeden produkt z jednym sklepem.

| Pole | Znaczenie |
|---|---|
| `Id` | Wewnętrzny klucz główny. |
| `ProductId` | Produkt. |
| `StoreId` | Sklep. |
| `UnitPrice` | Cena jednostkowa produktu. |
| `StockQuantity` | Dostępna liczba sztuk, liczba całkowita nieujemna. |

Wymagany jest unikalny indeks na parze (`ProductId`, `StoreId`): sklep ma jedną aktualną ofertę danego produktu.

Nie dodawać osobnego pola `Availability`. Dostępność wynika ze stanu:

- `StockQuantity > 0` – oferta dostępna;
- `StockQuantity = 0` – oferta niedostępna, ale nadal istnieje w bazie.

Łączna dostępna ilość produktu to suma `StockQuantity` ze wszystkich jego ofert.

### 2.5. DeliveryRule

Jedna encja/tabela przechowuje zarówno dane reguły, jak i warunek. Nie tworzyć osobnej tabeli `DeliveryRuleCondition`.

| Pole | Typ/znaczenie |
|---|---|
| `Id` | Wewnętrzny klucz główny, generowany przez bazę. Służy również jako ostatni tie-breaker. |
| `RuleCode` | Stabilny kod zewnętrzny używany podczas importu i aktualizacji reguły. |
| `StoreId` | Sklep, którego dotyczy reguła. |
| `Name` | Nazwa reguły. |
| `DeliveryCost` | Koszt dostawy wynikający z reguły, nieujemna wartość pieniężna. |
| `Priority` | Priorytet całkowity; większa liczba oznacza wyższy priorytet. |
| `IsActive` | Czy reguła jest aktywna. |
| `ConditionType` | `Always`, `StoreOrderValue` lub `CategoryOrderValue`. |
| `Operator` | Operator porównania, np. `GreaterThan`, `GreaterThanOrEqual`, `Equal`, `LessThan`, `LessThanOrEqual`; nullable dla `Always`. |
| `Value` | Próg pieniężny dla warunku; nullable dla `Always`. |
| `CategoryId` | Kategoria wymagana dla `CategoryOrderValue`; null dla pozostałych typów. |

Zasady spójności:

- `Always`: reguła nie ma operatora, wartości ani kategorii.
- `StoreOrderValue`: operator i wartość są wymagane; kategoria jest pusta.
- `CategoryOrderValue`: operator, wartość i kategoria są wymagane.
- Każdy sklep musi posiadać przynajmniej jedną aktywną regułę `Always`; pełni ona funkcję reguły domyślnej i ma niższy priorytet niż pozostałe reguły sklepu.
- Import i edycja nie mogą pozostawić sklepu bez aktywnej reguły `Always` ani bez aktywnych reguł.
- Reguły mogą mieć identyczne warunki, priorytet i koszt. Wewnętrzne `Id` jest unikalnym kluczem reguły i rozstrzyga remis przy wyborze reguły.
- `RuleCode` jest kluczem aktualizacji w obrębie sklepu. Import identyfikuje regułę parą (`StoreCode`, `RuleCode`); ten sam `RuleCode` może wystąpić w różnych sklepach.

### 2.6. Użytkownik i role

Uwierzytelnianie oraz role obsługuje ASP.NET Core Identity. Role: `User`, `Administrator`.

Pierwsze konto `Administrator` jest tworzone przez seed przy inicjalizacji aplikacji na podstawie danych konfiguracyjnych dostarczonych poza repozytorium. Nie tworzyć funkcji zarządzania kontami administratorów.

### 2.7. Koszyk

Nie tworzyć encji `ShoppingCart` ani `ShoppingCartItem` w PostgreSQL.

Po stronie klienta `localStorage` przechowuje jedynie dane potrzebne do odtworzenia koszyka, np. Koszyk jest przechowywany pod kluczem zawierającym wewnętrzny identyfikator zalogowanego użytkownika, aby różne konta używające tej samej przeglądarki miały osobne koszyki:

```json
{
  "version": 1,
  "items": [
    { "productId": 123, "quantity": 2 },
    { "productId": 456, "quantity": 1 }
  ]
}
```

Nie przechowywać w koszyku cen jednostkowych, stanów magazynowych, kosztów dostawy ani wyliczonego wyniku jako danych autorytatywnych. Ceny i stany wyświetlane w UI są informacyjne; serwer musi je ponownie sprawdzić przed obliczeniami.

Widok koszyka od razu pokazuje rozwinięte pozycje: nazwę produktu, orientacyjną średnią cenę za sztukę, ilość i wartość pozycji. Backend wyznacza referencyjny przydział każdej pozycji do ofert o najniższej cenie, z uwzględnieniem dostępnego stanu; przy remisie cen przydziela najpierw ofertę sklepu o niższym wewnętrznym ID. To przydzielenie służy wyłącznie do oszacowania i nie jest wynikiem optymalizacji.

Pesymistyczny szacunek dostawy jest sumą najwyższych kosztów aktywnych reguł dla sklepów wykorzystanych w referencyjnym przydziale. Szacunek całkowity to suma produktów i tej dostawy. Koszt reguły może zależeć od warunku, dlatego szacunek może być wyższy od faktycznej dostawy wybranej przez optymalizator; nie jest ofertą ani gwarantowaną ceną końcową. Serwer wylicza szacunek ponownie dla żądanej zawartości koszyka. Użytkownik może usunąć pojedynczy produkt albo wyczyścić cały koszyk. Po dodaniu produktu katalog wyświetla krótki, nieblokujący komunikat potwierdzający.

## 3. Reguły dostawy – obliczanie i wybór

### 3.1. Wartości używane do oceny warunku

Dla rozpatrywanego wariantu zakupów obliczyć oddzielnie dla każdego sklepu:

- `StoreOrderValue` – sumę wartości wszystkich produktów przydzielonych do tego sklepu;
- `CategoryOrderValue` – sumę wartości produktów konkretnej kategorii przydzielonych do tego sklepu.

Wartość produktu to `UnitPrice * AllocatedQuantity`.

Nie sumować wartości tej samej kategorii z różnych sklepów. Progi i warunki każdego sklepu są oceniane wyłącznie dla produktów przypisanych temu sklepowi.

### 3.2. Wybór pojedynczej reguły

Dla każdego sklepu, do którego przypisano co najmniej jeden produkt:

1. Odrzucić reguły nieaktywne.
2. Sprawdzić warunki wszystkich pozostałych reguł. `Always` zawsze spełnia warunek.
3. Spośród reguł spełniających warunki wybrać najwyższy `Priority`.
4. Przy remisie priorytetu wybrać niższy `DeliveryCost`.
5. Przy remisie priorytetu i kosztu wybrać najniższe `Id`.
6. Zastosować wyłącznie wybraną regułę. Koszty reguł nie sumują się.

Wymóg aktywnej reguły `Always` gwarantuje regułę domyślną, gdy warunki promocyjne nie są spełnione.

### 3.3. Prezentacja oszczędności na dostawie

Wynik pokazuje faktycznie naliczony koszt dostawy i zastosowaną regułę. Nie dodawać prezentacji oszczędności/rabatu widocznej w makiecie, ponieważ nie jest wymagana.

## 4. Formalizacja problemu optymalizacyjnego

Niech:

- `P` oznacza produkty w koszyku;
- `S` oznacza sklepy;
- `q_p` oznacza żądaną ilość produktu `p`;
- `x_(p,s)` oznacza liczbę sztuk produktu `p` przydzieloną do sklepu `s`;
- `stock_(p,s)` oznacza stan magazynowy oferty produktu `p` w sklepie `s`;
- `price_(p,s)` oznacza cenę jednostkową oferty.

Ograniczenia:

- `x_(p,s)` jest nieujemną liczbą całkowitą;
- dla każdego produktu suma przydziałów do sklepów musi równać się żądanej ilości: `sum_s x_(p,s) = q_p`;
- dla każdej oferty `x_(p,s) <= stock_(p,s)`;
- nie wolno zwrócić częściowej realizacji koszyka.

Funkcja celu jest porównywana leksykograficznie:

1. Minimalizuj `TotalCost = ProductCost + DeliveryCost`.
2. Wśród rozwiązań o identycznym `TotalCost` minimalizuj liczbę sklepów, do których przydzielono co najmniej jeden produkt.
3. Przy remisie wybieraj rozwiązanie z leksykograficznie najmniejszą listą wewnętrznych ID użytych sklepów, uporządkowaną rosnąco.

Jeśli powyższe kryteria są identyczne, nie ma dalszego kryterium biznesowego.

**Zaakceptowana metoda:** dokładne przeszukiwanie branch-and-bound z bezpiecznymi dolnymi ograniczeniami. Nie wolno kończyć obliczeń z wynikiem niepotwierdzonym jako optimum ani zastępować rozwiązania heurystyką.

Moduł optymalizacyjny powinien umożliwiać wymianę lub rozwój implementacji algorytmu bez ingerowania w warstwy Web, Infrastructure i model trwałych danych.

## 5. Kontrakt wejścia i wyjścia optymalizatora

### 5.1. Dane wejściowe

Optymalizator otrzymuje kompletny, spójny snapshot danych przygotowany przez warstwę aplikacyjną:

- pozycje koszyka: wewnętrzny identyfikator/kod produktu oraz żądana ilość;
- oferty: produkt, sklep, cena jednostkowa, stan magazynowy;
- kategorie produktów;
- aktywne reguły dostawy wraz z typem warunku, operatorem, wartością, kategorią, kosztem i priorytetem.

Optymalizator nie odczytuje PostgreSQL, nie zna EF Core, HTTP, Razor Pages, ASP.NET Identity ani usługi pocztowej.

### 5.2. Dane wyjściowe

Wynik powinien zawierać:

- dla każdego sklepu listę produktów i przydzielone ilości;
- cenę jednostkową i wartość każdej przydzielonej pozycji;
- wartość produktów w każdym sklepie;
- identyfikator/nazwę wybranej reguły dostawy i jej koszt;
- liczbę wykorzystanych sklepów;
- łączny koszt produktów;
- łączny koszt dostawy;
- całkowity koszt zakupów;
- rzeczywisty czas wykonania algorytmu w sekundach.

Wynik nie powinien zawierać jedynie sumy. Musi pozwolić aplikacji przedstawić użytkownikowi szczegółowe rozliczenie.

## 6. Przepływ koszyka i optymalizacji asynchronicznej

### 6.1. Przed uruchomieniem

1. Przeglądarka przechowuje identyfikatory produktów i ilości w `localStorage`.
2. Interfejs może wstępnie walidować ilości na podstawie danych katalogowych, ale jest to wyłącznie walidacja pomocnicza.
3. Po kliknięciu „Optymalizuj zakupy” przeglądarka wysyła identyfikatory produktów i ilości do serwera.
4. Serwer sprawdza uwierzytelnienie i rolę `User`.
5. Serwer weryfikuje istnienie produktów, dodatnie ilości, dostępne oferty i aktualne stany magazynowe.
6. Serwer pobiera aktualne ceny, stany i reguły dostawy z PostgreSQL. Nie przyjmuje cen i stanów z klienta.
7. Jeżeli danych nie można zrealizować w całości, żądanie jest odrzucane. Użytkownik otrzymuje czytelny komunikat wskazujący problematyczny produkt/ilość. Nie powstaje zadanie częściowej optymalizacji.
8. Jeżeli walidacja przejdzie, serwer tworzy niezmienny snapshot wejściowy dla danego zadania.

### 6.2. Utworzenie i wykonanie zadania

1. Serwer umieszcza zadanie w kolejce w pamięci procesu, np. opartej na `Channel<T>`.
2. Serwer natychmiast zwraca `HTTP 202 Accepted` z identyfikatorem zadania.
3. `BackgroundService` pobiera zadanie i uruchamia optymalizator.
4. Czas algorytmu jest mierzony po stronie serwera (np. przez `Stopwatch`), obejmując wykonanie algorytmu, a nie oczekiwanie w kolejce ani wysyłkę e-maila.
5. Status i wynik zadania są tymczasowo przechowywane w pamięci procesu, np. przez `IMemoryCache`/bezpieczny współbieżny magazyn danych.
6. Przeglądarka odpytuje serwer o status zadania i po zakończeniu pobiera wynik. Odpytywanie nie powinno blokować interfejsu.
7. Identyfikator zadania może być zapisany w `localStorage`, aby po ponownym otwarciu strony można było spróbować pobrać wynik.
8. Zadanie i wynik są dostępne wyłącznie właścicielowi zadania. Serwer musi wiązać zadanie z identyfikatorem zalogowanego użytkownika i weryfikować go przy każdym odczycie.

Przykładowe stany zadania: `Queued`, `Running`, `Completed`, `Failed`.

### 6.3. Błędy i nieaktualne dane

- Nieznany produkt, nieprawidłowa ilość lub spreparowane dane wejściowe są odrzucane po stronie serwera.
- Jeżeli stan zmienił się po dodaniu do koszyka, serwer odrzuca optymalizację i zwraca czytelny komunikat, zamiast po cichu ograniczać ilość lub proponować częściową realizację.
- Zdarzenia walidacyjne i błędy techniczne są rejestrowane na odpowiednim poziomie logowania. Zwykła nieaktualność koszyka nie musi być klasyfikowana jako incydent bezpieczeństwa.
- Użytkownik nie otrzymuje szczegółów wewnętrznego wyjątku ani stack trace.

### 6.4. Pamięć i utrata zadań

- Nie tworzyć tabeli koszyków, tabeli zadań optymalizacyjnych ani trwałej historii wyników w PostgreSQL.
- Kolejka zadań i wyniki są przechowywane w pamięci procesu.
- Restart/awaria procesu może spowodować utratę zadań oczekujących, wykonywanych i wyników. Jest to zaakceptowane ograniczenie projektu.
- Wyniki pozostają w pamięci procesu do restartu lub zakończenia procesu. Nie wprowadzać osobnego okresu automatycznego usuwania.

## 7. Wysyłanie wyniku e-mailem

- Próg `n` jest ustawieniem aplikacji edytowanym przez administratora.
- Wartość początkowa `n = 10` sekund.
- Po zakończeniu algorytmu porównać rzeczywisty czas jego wykonania z progiem.
- Jeśli `ElapsedSeconds > n`, wysłać wynik na e-mail zalogowanego użytkownika.
- Wysyłka następuje po zakończeniu obliczeń, nie po samym przekroczeniu progu.
- Wynik jest również dostępny w aplikacji, jeżeli zadanie/wynik nadal znajduje się w pamięci.
- Wiadomość zawiera to samo rozliczenie co ekran wyniku oraz rzeczywisty czas algorytmu w sekundach.
- Po pierwszej nieudanej próbie wykonać maksymalnie trzy ponowienia, co 5 minut (łącznie maksymalnie cztery próby: początkowa i trzy ponowienia). Po ostatnim niepowodzeniu zapisać błąd w logach.
- Wynik nie jest trwale zapisywany tylko po to, aby ponawiać wysyłkę. Jeśli proces serwera zakończy się przed zakończeniem zadania, zadanie i wynik mogą zostać utracone.
- Dostawcę/usługę pocztową dobrać podczas implementacji, wybierając najprostsze odpowiednie rozwiązanie.

## 8. Import skoroszytu Excel

### 8.1. Proponowany układ skoroszytu

Jeden plik `.xlsx` z arkuszami:

| Arkusz | Proponowane kolumny |
|---|---|
| `Categories` | `CategoryCode`, `Name` |
| `Products` | `ProductCode`, `Name`, `CategoryCode` |
| `Stores` | `StoreCode`, `Name` |
| `Offers` | `ProductCode`, `StoreCode`, `UnitPrice`, `StockQuantity` |
| `DeliveryRules` | `RuleCode`, `StoreCode`, `Name`, `DeliveryCost`, `Priority`, `IsActive`, `ConditionType`, `Operator`, `Value`, `CategoryCode` |

Jest to uzgodniony kontrakt pliku do implementacji importera. Nazwy i kody kolumn są stabilnymi identyfikatorami, a nie danymi produkcyjnymi.

### 8.2. Klucze importu

- Kategorie: `CategoryCode`.
- Produkty: `ProductCode`.
- Sklepy: `StoreCode`.
- Oferty: kombinacja (`ProductCode`, `StoreCode`).
- Reguły: para (`StoreCode`, `RuleCode`).

Kody są tekstowe. Nie identyfikować rekordów po nazwie.

Wewnętrzne `Id` reguły jest generowane przez bazę i pozostaje stabilne przy aktualizacji istniejącej reguły przez ten sam `RuleCode`. Nowa reguła otrzymuje nowe `Id`.

### 8.3. Zachowanie importu

- Rekord obecny w pliku i istniejący w bazie: aktualizacja.
- Rekord obecny w pliku i nieistniejący w bazie: dodanie.
- Rekord istniejący w bazie, ale nieobecny w pliku: bez zmian.
- Oferta obecna w pliku ze stanem `0`: oferta pozostaje w bazie ze stanem `0`.
- Brak oferty w pliku nie oznacza jej wyzerowania ani usunięcia.
- Duplikaty kluczy w obrębie skoroszytu są błędem walidacji.
- Błędne odwołania, np. oferta wskazująca nieistniejący kod produktu lub sklepu, blokują import.
- Najpierw wykonuje się walidację, a zapis jest transakcyjny. Błąd zapisu wycofuje całą transakcję.

### 8.4. Biblioteka Excel

Do odczytu skoroszytu XLSX użyć ClosedXML 0.105.1, dostępnej na licencji MIT.

## 9. Architektura rozwiązania

### 9.1. Styl

Modularny monolit z podziałem warstwowym. Jedna aplikacja wdrażana jako całość, jedna baza PostgreSQL. Nie używać mikroserwisów ani odrębnej infrastruktury kolejkowej.

### 9.2. Projekty rozwiązania

```text
ShoppingOptimizer/
├── src/
│   ├── ShoppingOptimizer.Web/
│   ├── ShoppingOptimizer.Application/
│   ├── ShoppingOptimizer.Domain/
│   ├── ShoppingOptimizer.Optimization/
│   └── ShoppingOptimizer.Infrastructure/
├── tests/
│   ├── ShoppingOptimizer.Domain.Tests/
│   ├── ShoppingOptimizer.Application.Tests/
│   └── ShoppingOptimizer.Optimization.Tests/
├── design/
│   └── mockups/
├── AGENTS.md
├── REQUIREMENTS.md
├── SPECIFICATION.md
└── ShoppingOptimizer.sln
```

### 9.3. Odpowiedzialności

**ShoppingOptimizer.Web**
- ASP.NET Core Razor Pages.
- Widoki kupującego i panel administratora.
- Logowanie/rejestracja i obsługa sesji przez Identity.
- JavaScript do `localStorage`, obsługi koszyka, wysyłania żądania optymalizacji i odpytywania statusu zadania.
- Nie implementuje algorytmu optymalizacji ani zapytań do bazy bezpośrednio w kodzie widoków.

**ShoppingOptimizer.Application**
- Przypadki użycia i koordynacja przepływów.
- Moduły logiczne: katalog, koszyk/walidacja, administracja, import, optymalizacja, powiadomienia i ustawienia.
- Interfejsy usług/repozytoriów/kolejki/poczty wymagane przez przypadki użycia.
- Mapowanie danych trwałych do wejściowych DTO optymalizatora.

**ShoppingOptimizer.Domain**
- Encje i reguły modelu biznesowego: Product, Category, Store, Offer, DeliveryRule.
- Typy domenowe i walidacje, które nie wymagają infrastruktury.
- Brak zależności od EF Core, ASP.NET Core, HTTP, plików Excel i poczty.

**ShoppingOptimizer.Optimization**
- Czysta biblioteka .NET odpowiedzialna za wyznaczenie globalnego optimum.
- Własne, jawne DTO wejściowe i wyjściowe.
- Brak zależności od PostgreSQL, EF Core, HTTP, Razor Pages, Identity, Excela i poczty.
- Możliwość wymiany/rozwoju algorytmu za wspólnym kontraktem.
- Pomiar czasu wykonania algorytmu.

**ShoppingOptimizer.Infrastructure**
- PostgreSQL i EF Core.
- Implementacje trwałego przechowywania danych i integracja ASP.NET Core Identity.
- Import i parsowanie XLSX.
- Wysyłka e-maili.
- Kolejka zadań w pamięci, implementacja `BackgroundService` i tymczasowy magazyn statusów/wyników.
- Logowanie, konfiguracja i seed pierwszego administratora.

### 9.4. Zależności projektów

Preferowany kierunek zależności:

- `Domain` – bez zależności od pozostałych projektów.
- `Optimization` – samodzielny moduł/biblioteka bez zależności od infrastruktury i UI; najlepiej bez zależności od `Domain`, z własnymi DTO.
- `Application` – zależy od `Domain` i `Optimization`.
- `Infrastructure` – implementuje interfejsy z `Application` i korzysta z `Domain`; może zawierać rejestrację usług.
- `Web` – korzysta z `Application`, a w composition root rejestruje `Infrastructure`.

Unikać cyklicznych referencji między projektami.

## 10. Stos technologiczny

| Obszar | Uzgodniona technologia / decyzja |
|---|---|
| Backend i web | ASP.NET Core / C# |
| Frontend | Razor Pages + HTML/CSS/JavaScript |
| Baza danych | PostgreSQL |
| ORM | Entity Framework Core |
| Uwierzytelnianie i role | ASP.NET Core Identity |
| Zadania długotrwałe | `BackgroundService` + kolejka w pamięci, np. `Channel<T>` |
| Magazyn wyników/statusów | pamięć procesu, np. `IMemoryCache` lub odpowiedni współbieżny magazyn |
| Import | XLSX; ClosedXML 0.105.1 (MIT) |
| Logowanie | `Microsoft.Extensions.Logging` |
| Testy | xUnit |

Docelowa wersja .NET to .NET 10 LTS. ASP.NET Core i EF Core używają linii 10.0, a provider PostgreSQL Npgsql używa linii 10.0.

## 11. Makiety interfejsu

Makiety znajdują się w `design/mockups/`.

- `customer/catalog.html` – publiczny katalog.
- `customer/cart.html` – koszyk.
- `customer/optimization.html` – oczekiwanie i wynik optymalizacji.
- `auth/login.html`, `auth/register.html` – uwierzytelnianie.
- `admin/dashboard.html` – pulpit administratora.
- `admin/catalog.html` – katalog administracyjny.
- `admin/offers.html` – oferty sklepów.
- `admin/stores.html` – sklepy.
- `admin/delivery-rules.html` – reguły dostawy pogrupowane według sklepów; przycisk edycji otwiera okno dialogowe. Nie ma przycisku tworzenia nowej reguły ani osobnego przycisku „Dezaktywuj”; aktywność edytuje się w formularzu reguły.
- `admin/import.html` – import XLSX.
- `admin/settings.html` – ustawienia aplikacji, w tym próg e-mailowy.

Makiety są wzorcem układu i interakcji. Nie kopiować ich jako produkcyjnej aplikacji bezpośrednio; przenieść uzgodniony wygląd i zachowania do Razor Pages. Makiety zawierają przykładowe dane, które nie są danymi produkcyjnymi.

## 12. Strategia testów

Testy automatyczne w xUnit.

### 12.1. Optimization.Tests – priorytet

- Przykłady z ręcznie wyliczonym optimum.
- Podział ilości jednego produktu między sklepy.
- Ograniczenia stock dla każdej oferty.
- Brak rozwiązania, jeżeli całego koszyka nie da się zrealizować.
- Naliczanie wartości zamówienia per sklep i per kategoria w sklepie.
- Wybór jednej reguły dostawy: priorytet, koszt, ID.
- Minimalizacja liczby sklepów przy identycznym koszcie.
- Porównanie wyniku algorytmu z prostym wyczerpującym sprawdzeniem małych zestawów testowych (oracle), aby wykrywać błędy w gwarancji optimum.

### 12.2. Domain.Tests

- Warunki encji i walidacje cen/stanów.
- Poprawność reguł dostawy.

### 12.3. Application.Tests

- Walidacja żądania optymalizacji.
- Odrzucenie nieaktualnego koszyka.
- Obsługa statusu zadania i autoryzacja dostępu właściciela.
- Zachowanie importu i reguły braku usuwania rekordów nieobecnych w pliku.

## 13. Uzgodnione decyzje

Na tym etapie nie ma otwartych decyzji właściciela blokujących implementację. Elementów występujących wyłącznie w makietach nie należy traktować jako dodatkowych wymagań funkcjonalnych.
