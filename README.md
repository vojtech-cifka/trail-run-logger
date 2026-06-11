# TrailRunLogger

Desktopova MAUI aplikace pro evidenci behu, tur, zavodu, tagu, statistik, importu/exportu a volitelneho pocasi podle lokace.

## Pozadavky

- .NET 10 SDK
- MAUI workload pro cilovou platformu
- macOS s MacCatalyst podporou nebo Windows

Overeni instalace:

```bash
dotnet --version
dotnet workload list
```

Pokud MAUI workload chybi:

```bash
dotnet workload install maui
```

## Spusteni

Z korene projektu:

```bash
dotnet restore TrailRunLogger.sln
dotnet build TrailRunLogger.sln
dotnet run --project TrailRunLogger/TrailRunLogger.csproj
```

Na macOS se aplikace sestavuje pro `net10.0-maccatalyst`. Na Windows projekt automaticky pridava Windows target framework.

## Prvni pouziti

1. Spustte aplikaci.
2. Vytvorte uzivatele pres `Create account`.
3. Prihlaste se, pokud nejste prihlaseni automaticky.
4. V zalozce `Activities` pridejte aktivitu.
5. V zalozce `Tags` spravujte tagy.
6. V zalozce `Stats` zkontrolujte souhrny a grafy.
7. V zalozce `Settings` pouzijte import, export nebo logout.

Data jsou ulozena lokalne v `FileSystem.AppDataDirectory` do souboru:

```text
users.json
activities.json
tags.json
```

## Import a export

Kvuli problemum s nativnimi file picker dialogy na MacCatalyst aplikace nepouziva systemovy vyber souboru. Dialogy se v tomto prostredi mohou zaseknout.

Import:

- Do pole `CSV or JSON import file path` vlozte cestu k `.csv` nebo `.json` souboru.
- Kliknete na `Import from path`.
- Alternativne lze pouzit `Import sample CSV` nebo `Import sample JSON`.

Export:

- Do pole `Export folder path` vlozte slozku, kam se ma export ulozit.
- Vychozi slozka je `FileSystem.AppDataDirectory/exports`.
- Kliknete na `Export activities (JSON)` nebo `Export activities (CSV)`.

Ukazkova data jsou v:

```text
TrailRunLogger/SampleData/import-sample-activities.csv
TrailRunLogger/SampleData/import-sample-portable.json
```

## Pocasi

Pri ulozeni aktivity s koordinaty nebo nazvem lokace se aplikace pokusi doplnit pocasi pres Open-Meteo. Selhani site nebo API neni fatalni; aktivita se ulozi bez pocasi.

## Zname poznamky pro MacCatalyst

Pri spusteni se mohou v konzoli objevit nativni MacCatalyst/MAUI logy typu `performFetchWithCompletionHandler`, `NSMapGet` nebo informace o appearance transition. Pokud aplikace normalne bezi, nejsou to chyby aplikacni logiky.

## Rychly smoke test

Pred odevzdanim/spojenim vetve:

```bash
dotnet build TrailRunLogger.sln
```

Ocekavani: build skonci s `0 warnings` a `0 errors`.

Rucne v aplikaci overte:

1. Registrace noveho uzivatele.
2. Logout a opetovne prihlaseni.
3. Vytvoreni, editace a smazani aktivity.
4. Vytvoreni, prejmenovani a smazani tagu.
5. Import sample CSV a sample JSON.
6. Zobrazeni statistik a grafu.
7. Export do JSON a CSV.

## Architektura

- `Models/` obsahuje domenove modely.
- `Services/` obsahuje business logiku, storage, import/export, navigaci, souborove helpery a pocasi.
- `ViewModels/` pouzivaji CommunityToolkit.Mvvm (`ObservableObject`, `ObservableProperty`, `RelayCommand`).
- `Views/` obsahuje MAUI XAML stranky a minimalni UI code-behind.

Business logika je v injectable sluzbach, ne ve statickych service tridach. Sluzby nezobrazuji alerty ani nenaviguji primo pres UI, s vyjimkou specializovane `IAppNavigationService`.
