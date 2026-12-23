# ShoppingOptimizer

## Uruchomienie lokalne

1. Uruchom Docker Desktop.
2. W katalogu projektu wykonaj:

   ```powershell
   docker compose up --build -d
   ```

3. Otwórz `http://localhost:8080`.

Gotowe. Docker sam wczytuje `.env.example`. Nie trzeba tworzyć ani edytować `.env`.

Konto administratora: `admin@example.test` / `ReplaceMe123!`. Konto użytkownika można utworzyć przez „Utwórz konto”.

Wiadomości e-mail są przechwytywane lokalnie przez Mailpit: `http://localhost:8025`. Nie są wysyłane do internetu.

Przykładowy katalog (50 kategorii, 10 sklepów i 1000 produktów) ładuje się automatycznie przy pierwszym uruchomieniu.

Zatrzymanie aplikacji bez kasowania danych:

```powershell
docker compose down
```

## Dane przykładowe do importu

W `design/sample-data/` są skoroszyty `ShoppingOptimizer-sample-valid.xlsx` i `ShoppingOptimizer-sample-invalid.xlsx`. Drugi zawiera błędny stan magazynowy i powinien zostać odrzucony bez częściowego zapisu.

## Weryfikacja kodu

```powershell
dotnet test ShoppingOptimizer.sln
dotnet build ShoppingOptimizer.sln
```
