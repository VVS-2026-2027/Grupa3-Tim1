# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Ajdin Lončarić
* **Broj indeksa:** 19860
* **Tim / Grupa:** Tim 1 / Grupa 3
* **Analizirana metoda:** `RezervacijaController.ConfirmPayment()` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira. 

Nije potrebno proširivati metodu, jer je ručno izračunata ciklomatska kompleksnot metode `ConfirmPayment` 21 što je veće od 7.

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `[2771f18]`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `[21]` | `[31]` | `[IDE (Roslyn) broji i logičke operatore unutar lambdi: `\|\|` pri traženju korisnika (+1) i po tri && u provjeri zauzetosti za PC, PlayStation i XBox (+9), pa je 21 + 10 = 31.]` |
| **Broj linija koda (LOC)** | - | `[174 (Source) / 70 (Executable)]` | - |
| **Indeks održavanja (MI)** | - | `[31]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[33]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
    *![Kontrolni graf (CFG)](dodatak_izvjestaju/Ajdin_Lončarić/Kontrolni_graf_CFG.jpg)*
* **Screenshot IDE Code Metrics alata:**
  *![Code Metrics](dodatak_izvjestaju/Ajdin_Lončarić/CodeMetrics.png)*
* **Raspisane putanje u kontrolom grafu:** *(Iz nacrtanog kontrolnog grafa raspisati sve moguće putanje izvršenja koda na osnovu kojih će u nastavku biti kreirani testni slučajevi)*

Putanja kroz graf nije konačna (petlje 10, 13, 18, 23), pa se koristi **bazni skup od 21 linearno nezavisne putanje** (metoda baznih putanja; broj putanja = V(G)). Skup je generisan programski iz liste grana i rang matrice je provjeren (rang = 21). Od 21 putanje, **17 je izvodljivo**:

| # | Putanja (čvorovi) | Opis |
| :-: | :--- | :--- |
| P1 | 1→2 | korisnik ne postoji |
| P2 | 1→3→10→11→10→30 | nema loyalty, jedini sat je prošao |
| P3 | 1→3→4→10→11→10→30 | loyalty postoji, bodova < 50, sat prošao |
| P4 | 1→3→10→11→10→11→10→30 | dva prošla sata |
| P5 | 1→3→10→11→12→13→27→28 | PC, nema nijednog PC-a |
| P6 | 1→3→10→11→12→17→18→27→28 | PlayStation, nema uređaja |
| P7 | 1→3→10→11→12→17→22→27→28 | nepoznat tip uređaja |
| P8 | 1→3→4→5→7→9→10→11→10→30 | bodova ≥ 50, ne ograničavaju se, popust ≤ cijena |
| P9 | 1→3→10→11→12→17→22→23→27→28 | XBox, nema uređaja |
| P10 | 1→3→4→5→6→7→9→10→11→10→30 | traži se više bodova nego što ih ima |
| P11 | 1→3→4→5→7→8→9→10→11→10→30 | popust veći od cijene |
| P12 | 1→3→10→11→12→13→14→15→13→27→28 | PC zauzet, više nema PC-eva |
| P13 | 1→3→10→11→12→17→18→19→20→18→27→28 | PlayStation zauzet, nema više |
| P14 | 1→3→10→11→12→13→14→15→16→27→29→10→30 | PC slobodan, uspješna rezervacija |
| P15 | 1→3→10→11→12→17→22→23→24→25→23→27→28 | XBox zauzet, nema više |
| P16 | 1→3→10→11→12→17→18→19→20→21→27→29→10→30 | PlayStation uspješno |
| P17 | 1→3→10→11→12→17→22→23→24→25→26→27→29→10→30 | XBox uspješno |

**Neizvodljive bazne putanje (4):** tri putanje koje koriste grane `14→13`, `19→18`, `24→23` (uređaj iz tabele `PC`/`PlayStation`/`XBox` uvijek postoji i u tabeli `Uredjaj` jer ih nasljeđuje, pa je `!postojiUredjaj` uvijek `false`) i putanja u kojoj petlja po satima ima 0 iteracija (`Split(',')` uvijek vraća bar jedan element, pa `sati` nikad nije prazna).

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `[V(G)=21 znatno prelazi preporučenu granicu od 10, što znači da je za potpunu pokrivenost potrebno bar 21 nezavisan test, a metoda je teško razumljiva i održiva. Uzroci su tri skoro identična bloka za PC/PlayStation/XBox, ugniježdene petlje sa upitima u bazu u svakoj iteraciji i miješanje odgovornosti (loyalty popust, traženje uređaja, plaćanje). Testabilnost je otežana jer metoda direktno zavisi od DbContext-a, `DateTime.Now` i HTTP konteksta.]`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[5c5a49c]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `Primijenjeno. Tri continue naredbe iza !postojiUredjaj su nedostižne, pa su pokrivene sve izvodljive naredbe, a ne 100% svih.` | `TC03_SretniPut_PC_BezLoyalty`, `TC10_PlayStation_Uspjeh`, `TC11_XBox_Uspjeh`, `TC01_KorisnikNePostoji_VracaGresku`, `TC06_MCDC_50Bodova_PopustPrimijenjen`, `TC07_...`, `TC08_...` |
| **Branch (Decision) coverage** | `Da` | `Primijenjeno. Grane 14→13, 19→18 i 24→23 su neizvodljive (svaki PC/PlayStation/XBox je nasljeđivanjem uvijek i u tabeli Uredjaj), pa je maksimalna pokrivenost svih grana 100% izvodljivih grana, a ne 100% svih.` | `TC01`, `TC03`–`TC12`, `TC14`, `TC15`, `TC28`–`TC31` |
| **Condition coverage** | `Da` | `Primijenjeno na uslov loyalty (A && B) i uslov zauzetosti (4 uslova u lambdi).` | `TC04`, `TC05`, `TC06`, `TC02` (drugi operand `\|\|`), `TC17`, `TC18`, `TC19`, `TC20`, `TC21` |
| **MCDC coverage** | `Da` | `Primijenjeno na uslov loyalty != null && loyaltyPointsToUse >= 50 (3 testa za N+1 = 3).` | `TC04_MCDC_...`, `TC05_MCDC_...`, `TC06_MCDC_...` |
| **Loop coverage** | `Da` | `Petlje po satima (0 izvršavanja nemoguće – Split vraća ≥1 element; 1, 2, više iteracija) i po uređajima (0, 1, 2, više iteracija).` | `TC09`, `TC32`, `TC22`, `TC23`, `TC13`, `TC14`, `TC15`, `TC16`, `TC28`–`TC31` |
| **Data flow coverage** | `Da` | `Primijenjeno za varijable loyaltyPointsToUse, loyaltyDiscount, finalPrice i slobodanUredjajId (def-use parovi).` | `TC06`, `TC07`, `TC08`, `TC22`, `TC24`, `TC25`, `TC26`, `TC27` |
| **Path coverage** | `Ne` | `Beskonačan broj puteva zbog petlji; umjesto toga pokrivena metoda baznih putanja (17 od 21 izvodljivo, vidjeti 1.2).` | `TC32`, `TC24`, `TC25` (+ svi testovi sretnog puta) |


### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `TC01_KorisnikNePostoji_VracaGresku` | korisnika nema; (S,"10","PC","Kartica",10,0) | redirect `UserCreate`, `TempData["Greska"]`, nema rezervacija | 1 → 2 |
| **TC-02** | `TC02_KorisnikPronadjenSamoPoEmailu_Uspjeh` | Id iz claim-a netačan, email tačan; (S,"10","PC",..,10,0) | redirect `Home/Index`, rezervacija za korisnika | 1 → 3 → 10 → 11 → 12 → 13 → 14 → 15 → 16 → 27 → 29 → 10 → 30 |
| **TC-03** | `TC03_SretniPut_PC_BezLoyalty` | (S,"10","PC","Kartica",10,0) | rezervacija 10–11h, `Placanje.Iznos`=10 | 1 → 3 → 10 → 11 → 12 → 13 → 14 → 15 → 16 → 27 → 29 → 10 → 30 |
| **TC-04** | `TC04_MCDC_LoyaltyNull_BodoviSeIgnorisu` | nema loyalty zapisa; (S,"10","PC",..,10,100) | `Iznos`=10 | 1 → 3 → 10 → … → 30 |
| **TC-05** | `TC05_MCDC_49Bodova_BezPopusta` | loyalty 200; (…,10,49) | bodovi ostaju 200, `Iznos`=10 | 1 → 3 → 4 → 10 → 11 → … → 30 |
| **TC-06** | `TC06_MCDC_50Bodova_PopustPrimijenjen` | loyalty 200; (…,10,50) | bodovi 150, `Iznos`=9.0 | 1 → 3 → 4 → 5 → 7 → 9 → 10 → … → 30 |
| **TC-07** | `TC07_TrazenoViseBodovaNegoImaKorisnik_Ogranicenje` | loyalty 80; (…,10,100) | bodovi 0, `Iznos`=8.4 | 1 → 3 → 4 → 5 → 6 → 7 → 9 → 10 → … → 30 |
| **TC-08** | `TC08_PopustVeciOdCijene_OgranicenNaCijenu` | loyalty 1000; (…,4,500) | bodovi 800, `Iznos`=0 | 1 → 3 → 4 → 5 → 7 → 8 → 9 → 10 → … → 30 |
| **TC-09** | `TC09_SamoProsliSat_NistaSeNeRezervise` | (J,"10","PC",..,10,0) | uspjeh, 0 rezervacija i 0 plaćanja | 1 → 3 → 10 → 11 → 10 → 30 |
| **TC-10** | `TC10_PlayStation_Uspjeh` | (S,"10","PlayStation","Gotovina",12,0) | rezervacija PlayStation-a | 12 → 17 → 18 → 19 → 20 → 21 → 27 → 29 |
| **TC-11** | `TC11_XBox_Uspjeh` | (S,"10","XBox",..,12,0) | rezervacija XBox-a | 17 → 22 → 23 → 24 → 25 → 26 → 27 → 29 |
| **TC-12** | `TC12_NepoznatTipUredjaja_Greska` | (S,"10","Laptop",..,10,0) | greška `UserCreate` | 12 → 17 → 22 → 27 → 28 |
| **TC-13** | `TC13_Petlja_NulaUredjaja_Greska` | u bazi samo PlayStation; tip "PC" | greška | 12 → 13 → 27 → 28 |
| **TC-14** | `TC14_Petlja_PrviZauzet_BiraDrugi` | 2 PC, prvi zauzet u 10h | bira se drugi PC | 13 → 14 → 15 → 13 → 14 → 15 → 16 → 27 → 29 |
| **TC-15** | `TC15_Petlja_SviZauzeti_Greska` | 3 PC, svi zauzeti | greška | 13 → 14 → 15 → 13 → … → 13 → 27 → 28 |
| **TC-16** | `TC16_Petlja_ViseIteracija_PrekidNaZadnjem` | 5 PC, prva 4 zauzeta | bira se peti | petlja 13–15 izvršena 5 puta, 16 |
| **TC-17** | `TC17_Zauzetost_NeaktivnaRezervacijaNeBlokira` | preklapajuća rezervacija status Otkazana | uređaj se rezerviše | 15 (Status ≠ Aktivna) → 16 |
| **TC-18** | `TC18_Zauzetost_ZauzetDrugiUredjaj_PrviSeBira` | 2 PC, zauzet samo drugi | bira se prvi | 15 (UredjajId ≠ id) → 16 |
| **TC-19** | `TC19_Zauzetost_GranicaPostojecaZavrsavaKadNovaPocinje` | postojeća 9–10h, nova 10–11h | slobodno, rezervacija uspije | 15 (VrijemeDo > vrijemeOd = false) → 16 |
| **TC-20** | `TC20_Zauzetost_GranicaPostojecaPocinjeKadNovaZavrsava` | postojeća 11–12h, nova 10–11h | slobodno | 15 (VrijemeOd < vrijemeDo = false) → 16 |
| **TC-21** | `TC21_Zauzetost_DjelimicnoPreklapanje_Zauzet` | postojeća 10:30–11:30, nova 10–11h | greška | 15 (sva 4 uslova true) → 13 → 27 → 28 |
| **TC-22** | `TC22_Petlja_DvaSata_IznosPodijeljen` | (S,"10,11","PC",..,10,0) | 2 rezervacije, 2 plaćanja po 5 | … 29 → 10 → 11 → … → 29 → 10 → 30 |
| **TC-23** | `TC23_Petlja_TriSata` | (S,"10,11,12","PC",..,9,0) | 3 rezervacije, svako plaćanje 3 | petlja 10 izvršena 3 puta |
| **TC-24** | `TC24_Putanja_ProsliPaBuduci_IznosDijeliSaSvimSatima` | (danas,"0,24","PC",..,10,0) | 1 rezervacija, `Iznos`=5 (dijeli se sa 2 iako je 1 sat preskočen) | 10 → 11 → 10 → 11 → 12 → 13 → … → 29 → 10 → 30 |
| **TC-25** | `TC25_DjelimicanNeuspjeh_RezervacijaSpremljenaPlacanjeNije` | loyalty 200, 11h zauzet; (S,"10,11","PC",..,10,50) | greška, 1 rezervacija u bazi, 0 plaćanja, bodovi 150 | 1 → 3 → 4 → 5 → 7 → 9 → 10 → 11 → … → 29 → 10 → 11 → 12 → 13 → 14 → 15 → 13 → 27 → 28 |
| **TC-26** | `TC26_NeispravanFormatSati_FormatException` | sati = "abc" | `FormatException` | 1 → 3 (izuzetak u `int.Parse`) |
| **TC-27** | `TC27_NullSati_NullReferenceException` | sati = `null` | `NullReferenceException` | 1 → 3 (izuzetak u `Split`) |
| **TC-28** | `TC28_PlayStation_PrviZauzet_BiraDrugi` | 2 PlayStation-a, prvi zauzet | bira se drugi | 17 → 18 → 19 → 20 → 18 → 19 → 20 → 21 → 27 → 29 |
| **TC-29** | `TC29_XBox_PrviZauzet_BiraDrugi` | 2 XBox-a, prvi zauzet | bira se drugi | 22 → 23 → 24 → 25 → 23 → 24 → 25 → 26 → 27 → 29 |
| **TC-30** | `TC30_PlayStation_NemaUredjaja_Greska` | samo PC u bazi; tip "PlayStation" | greška | 17 → 18 → 27 → 28 |
| **TC-31** | `TC31_XBox_SviZauzeti_Greska` | 1 XBox, zauzet | greška | 22 → 23 → 24 → 25 → 23 → 27 → 28 |
| **TC-32** | `TC32_DvaProsliSata_NistaSeNeRezervise` | (J,"10,11","PC",..,10,0) | uspjeh, ništa se ne rezerviše | 1 → 3 → 10 → 11 → 10 → 11 → 10 → 30 |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
    ![Testovi](dodatak_izvjestaju/Ajdin_Lončarić/test_runner.png)
    ![Pokrivenost](dodatak_izvjestaju/Ajdin_Lončarić/code_coverage.png)

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `BenchmarkDotNet (MemoryDiagnoser, 3 warm-up + 30 mjerenih iteracija po metodi, svaka iteracija nad svježom InMemory bazom)`

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[31c78f0]` | `[Početno stanje metode]` | `[5.215 ms]` | `[584.58 KB]` | `[31]` | `[31]` |
| **1. Keširanje podataka + lazy evaluacija** | `[1c5fc5c]` | `[Liste uređaja (`PC`/`PlayStation`/`XBox`) se učitavaju iz baze tek kad zatrebaju i pamte se (`??=`) umjesto da se učitavaju u svakoj iteraciji petlje po satima (`ConfirmPayment1`).]` | `[4.765 ms]` | `[571.28 KB]` | `[31]` | `[30]` |
| **2. Eliminacija redundantnih izraza + izdvajanje invarijanti iz petlje** | `[9e5c7b3]` | `[Uklonjen uvijek istinit upit `Uredjaj.AnyAsync(u => u.Id == ...)` po uređaju, a `finalPrice / sati.Count` i `DateTime.Now` se računaju jednom izvan petlje (`ConfirmPayment2`).]` | `[3.328 ms]` | `[392.63 KB]` | `[28]` | `[32]` |
| **3. Unswitching petlje + lookup** | `[3694bdc]` | `[Odluka o tipu uređaja se donosi jednom prije petlje (jedna lista Id-eva umjesto tri duplirane petlje), a jedan upit po satu vraća skup zauzetih uređaja umjesto jednog upita po uređaju (`ConfirmPayment3`).]` | `[2.220 ms]` | `[207.42 KB]` | `[16]` | `[37]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[91f1822]`
 **Kratka analiza (maksimalno 4 rečenice):** `[Keširanje je smanjilo broj upita nad tabelom uređaja, dok su uklanjanje redundantnog upita i unswitching najviše ubrzali izvršavanje (vrijeme je palo sa 5.215 ms na 2.220 ms, odnosno za 57.4%) jer se broj upita za provjeru zauzetosti po satu sveo na 1 umjesto $2 \cdot k$ ($k$ = broj provjerenih uređaja). Alocirana memorija se smanjila za 64.5% (sa 584.58 KB na 207.42 KB) jer se umjesto ponovljenog učitavanja kompletnih entiteta i izvršavanja većeg broja EF Core upita dohvata samo jedna lista identifikatora. McCabe kompleksnost je pala sa 31 na 28 uklanjanjem tri suvišne provjere postojanja uređaja, a zatim na 16 nakon što su tri duplirane petlje spojene u jednu (unswitching), čime je eliminisana redundantna logika grananja. Indeks održavanja (MI) je porastao sa 31 na 37 jer je metoda postala znatno kraća, linearnija i preglednija.]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[cef29e0]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level: *Extract a routine* | Predugačka metoda `ConfirmPayment` razbijena je na pet manjih metoda sa jasnim imenima (`NadjiPrijavljenogKorisnikaAsync`, `ParsirajSate`, `PrimijeniLoyaltyPopust`, `PronadjiSlobodanUredjajIdAsync`, `SacuvajRezervacijuAsync`), pa glavna metoda `ConfirmPayment4` sada samo pregledno poziva te korake jedan za drugim. |
| **2.** | Replace Magic Number | Data Level: *Replace a magic number with a named constant* | Umjesto da u kodu stoje "goli" brojevi i tekstovi (`50` i poruke o greškama) čije značenje nije odmah jasno, uvedene su konstante sa opisnim imenima (`PointsPerKM`, `MinLoyaltyPointsToUse`, `PorukaKorisnikNijePronadjen`, `PorukaNemaSlobodnogUredjaja`). |
| **3.** | Combine Similar Routines | Routine Level: *Combine similar routines by parameterizing them* | Umjesto tri skoro identična dijela koda za `PC`, `PlayStation` i `XBox`, napravljena je jedna zajednička metoda `UcitajIdeveUredjajaAsync(deviceType)` koja prima tip uređaja kao parametar. |
| **4.** | Use Local Variable  | Data Level: *Use a local variable for local purposes rather than a parameter* | U metodi `PrimijeniLoyaltyPopust` više se ne mijenja direktno ulazni parametar `loyaltyPointsToUse`, već je napravljena posebna lokalna varijabla `bodoviZaIskoristiti` za računanje unutar metode. |
| **5.** | Decompose Boolean Expression / Return Early | Statement Level: *Decompose a boolean expression* i *Return as soon as you know the answer instead of assigning a return value within nested if-then-else statements* | Složeni `if` uslovi i duboko uvučeni `if-else` blokovi su pojednostavljeni tako da metoda odmah vraća rezultat ili grešku čim zna ishod (`return 0` i `Math.Min`), bez nepotrebnog grananja. |
| **6.** | Extract Method (ponovljen kod) | Statement Level: *Consolidate fragments that are duplicated within different parts of a conditional* | Dvije iste linije koda koje su se ponavljale u više `if` grana (`TempData["Greska"]` i `RedirectToAction`) izvučene su u jednu zajedničku pomoćnu metodu `PrijaviGresku`. |
| **7.** | Replace Expression with Routine / Intermediate Variable | Data Level: *Replace an expression with a routine* i *Introduce an intermediate variable* | Izraz `finalPrice / sati.Count` koji se ponavljao spašen je u posebnu varijablu `iznosPoSatu` sa jasnim nazivom, a provjera zauzetih uređaja je izdvojena u zasebnu metodu kako se isti upit ne bi ponavljao. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[16]` | `[5]` | `[-11]` |
| **Broj linija koda (LOC executable)** | `[50]` | `[18]` | `[-32]` |
| **Indeks održavanja (MI)** | `[37]` | `[53]` | `[+16]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  ![Metrike nakon refaktoringa](dodatak_izvjestaju/Ajdin_Lončarić/Finalno_stanje_CodeMetrics.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Refaktoring nije mijenjao vanjsko ponašanje (svih 32 testa prolazi nad ConfirmPayment4), ali je kompleksnost glavne metode pala sa 16 na 5 jer je logika razdvojena u male metode sa jednom odgovornošću. Zbog toga je MI porastao, a svaka izdvojena metoda se može testirati i razumjeti zasebno. Zbirna kompleksnost svih metoda ostaje slična, jer refaktoring raspoređuje, a ne briše grananja.]`