# ShoppingOptimizer – makiety interfejsu (HTML/CSS/JS) · v0.2

To lokalny prototyp wizualny przygotowany jako materiał referencyjny dla dalszej implementacji aplikacji ASP.NET Core / Razor Pages.

## Uruchomienie

1. Rozpakuj archiwum.
2. Otwórz `index.html` w przeglądarce.
3. Wybierz ekran kupującego lub administratora.

Nie jest wymagany Node.js, serwer WWW ani instalacja zależności. Prototyp korzysta wyłącznie z lokalnych plików.

## Co można sprawdzić

- Katalog: wyszukiwanie, filtrowanie kategorii i dodawanie produktów.
- Koszyk: zmiana ilości, usuwanie pozycji, podgląd sumy.
- Optymalizacja: demonstracja widoku oczekiwania i przykładowego wyniku.
- Logowanie i rejestracja: układ formularzy.
- Panel administratora: produkty, oferty sklepów, sklepy, reguły dostawy, import XLSX i ustawienia.
- Reguły dostawy: lista pogrupowana według sklepów; przycisk „Edytuj” otwiera okno dialogowe z podglądem warunku i formularzem demonstracyjnej edycji.

Koszyk prototypu jest przechowywany w `localStorage` przeglądarki. Symulacja optymalizacji jest wykonywana w JavaScript i nie łączy się z backendem.

## Ważne ograniczenia

- Wszystkie dane, ceny, sklepy i wyniki są przykładowe.
- Formularze administracyjne i uwierzytelnianie są wizualnymi makietami; nie zapisują zmian do bazy. Edycja reguł dostawy aktualizuje wyłącznie bieżący podgląd strony.
- Widok optymalizacji symuluje zadanie. Docelowa aplikacja będzie przesyłać koszyk do serwera, otrzymywać identyfikator zadania (np. odpowiedź HTTP 202 Accepted), a następnie asynchronicznie sprawdzać jego status.
- Makiety są wzorcem wyglądu i przepływu ekranów, a nie gotową implementacją produkcyjną.

## Struktura

- `customer/` – katalog, koszyk, wynik optymalizacji.
- `auth/` – logowanie i rejestracja.
- `admin/` – panel administratora.
- `assets/` – wspólne style i zachowania JavaScript.
