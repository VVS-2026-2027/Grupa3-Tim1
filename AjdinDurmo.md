# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** [Ajdin Durmo]
* **Broj indeksa:** [19867]
* **Tim / Grupa:** [1/3]
* **Analizirana metoda:** `TakmicenjeController.UcitajIzVanjskogSistema()` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

U slučaju da je kompleksnost odabrane metode manja od 7, potrebno je proširiti i obrazložiti na koji je način to urađeno. Metoda mora da se kompajlira. 

Metodu nije potrebno proširivati.

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `[e64d72b]`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `[7]` | `[13]` | `[Kontrolni graf prikazuje samo osnovne odluke metode, dok rezultat IDE alata odgovara i dodatnim tačkama odlučivanja unutar izraza: tri operatora `??`, dva operatora `?.` i jedan operator `&&` unutar lambda izraza.]` |
| **Broj linija koda (LOC)** | - | `[63 (Source) / 27 (Executable)]` | - |
| **Indeks održavanja (MI)** | - | `[45]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[29]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  *![Kontrolni dijagram](dodatak_izvjestaju/Ajdin_Durmo/KontrolniGraf.jpg)*
* **Screenshot IDE Code Metrics alata:**
  *![Code Metrics](dodatak_izvjestaju/Ajdin_Durmo/CodeMetrics1.png)*

* **Raspisane putanje u kontrolnom grafu:**

  - **P1:** 1 → 2 → 4 → 5 → 7 → 16
    
    U bazi nema prošlih takmičenja, a vanjski sistem vraća 
    null vrijednost. Metoda završava bez dodavanja takmičenja.
  - **P2:** 1 → 2 → 3 → 4 → 5 → 7 → 16
    
    U bazi postoje prošla takmičenja koja se brišu, nakon 
    čega vanjski sistem vraća null vrijednost.
  - **P3:** 1 → 2 → 4 → 5 → 6 → 7 → 16
    
    U bazi nema prošlih takmičenja, a vanjski sistem vraća 
    praznu listu takmičenja.
  - **P4:** 1 → 2 → 4 → 5 → 6 → 8 → 15 → 16
    
    Dolazi se do foreach petlje, ali se njeno tijelo ne 
    izvršava nijednom. Ova putanja nije izvodljiva zbog 
    prethodne provjere da lista nije prazna.
  - **P5:** 1 → 2 → 4 → 5 → 6 → 8 → 9 → 10 → 12 → 13 → 8 → 15 → 16
    
    Vanjski sistem vraća jedno takmičenje čiji datum nije 
    dostavljen. Takmičenje već postoji u bazi, zbog čega 
    se ne dodaje ponovo.
  - **P6:** 1 → 2 → 4 → 5 → 6 → 8 → 9 → 10 → 11 → 12 → 13 → 8 → 15 → 16
    
    Vanjski sistem vraća jedno takmičenje čiji je datum 
    dostavljen i pokušava se parsirati. Takmičenje već 
    postoji u bazi, zbog čega se ne dodaje ponovo.
  - **P7:** 1 → 2 → 4 → 5 → 6 → 8 → 9 → 10 → 11 → 12 → 13 → 14 → 8 → 15 → 16
    
    Vanjski sistem vraća jedno takmičenje čiji je datum 
    dostavljen i pokušava se parsirati. Takmičenje ne 
    postoji u bazi, zbog čega se kreira novi objekat 
    i dodaje u bazu podataka.

  Na osnovu ciklomatske kompleksnosti V(G) = 7 izdvojeno
  je sedam linearno nezavisnih putanja kontrolnog grafa.
  Putanja P4 nije izvodljiva zbog prethodne provjere
  da lista takmičenja nije prazna. Zbog postojanja
  foreach petlje ukupan broj putanja nije ograničen.

### 1.3. Diskusija kvaliteta koda
 **Kratka analiza (maksimalno 3 rečenice):** `Ciklomatska kompleksnost metode iznosi 7 
prema ručnom proračunu, odnosno 13 prema IDE alatu, što ukazuje 
na povećanu složenost testiranja zbog većeg broja mogućih 
putanja izvršavanja. Indeks održavanja od 45 ukazuje na 
prostor za poboljšanje čitljivosti i održivosti koda. 
Vrijednost Class Coupling metrike od 29 ukazuje na povezanost 
metode s većim brojem drugih tipova, što može otežati njeno 
izolovano testiranje i održavanje.`

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[7d31c68]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | Da | Ostvareno 100% pokrivenosti linija analizirane metode prema IDE alatu. | `T01–T06` |
| **Branch (Decision) coverage** | Da | Testirane obje grane osnovnih odluka u CFG-u i dodatna grananja operatora `??` i `?.`. | `T01–T06`, `T08`, `T10–T12` |
| **Condition coverage** | Da | Testirani pojedinačni uslovi složenih logičkih izraza. | `T01`, `T03`, `T06`, `T09–T12`, `T15` |
| **MCDC coverage** | Da | Testiran nezavisni utjecaj pojedinačnih uslova složenih izraza, uz short-circuit evaluaciju. | `T01`, `T03`, `T06`, `T09` |
| **Loop coverage** | Da | Testirani povratak prije petlje te izvršavanje jedne, dvije i više iteracija; ulazak u petlju sa praznom listom nije moguć. | `T01`, `T03`, `T06`, `T07`, `T08` |
| **Data flow coverage** | Da | Testirane def-use putanje varijabli `podaci`, `datum` i `postoji`. | `T01`, `T04–T06`, `T09`, `T13`, `T14` |
| **Path coverage** | Da (bazne putanje) | Pokriveno šest odabranih izvodljivih baznih putanja, dok P4 nije izvodljiva. Potpuna pokrivenost svih putanja nije ostvariva zbog petlje. | `T01–T06` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `T01_ApiVracaNull_NemaDodavanjaTakmicenja` | Prazna baza, API vraća `null`. | Baza ostaje prazna, odgovarajuća poruka i preusmjeravanje na `Index`. | **P1:** `1 → 2 → 4 → 5 → 7 → 16` |
| **TC-02** | `T02_PostojiprosloTakmicenje_BriseSeIzBaze` | Jedno prošlo takmičenje u bazi, API vraća `null`. | Prošlo takmičenje se briše, preusmjeravanje na `Index`. | **P2:** `1 → 2 → 3 → 4 → 5 → 7 → 16` |
| **TC-03** | `T03_ApiVracaPraznuListu_NemaDodavanja` | Prazna baza, API vraća `[]`. | Nema dodavanja takmičenja, odgovarajuća poruka i preusmjeravanje. | **P3:** `1 → 2 → 4 → 5 → 6 → 7 → 16` |
| **TC-04** | `T04_PostojeciBezDatuma_NeDodajeDuplikat` | Postojeće današnje takmičenje, API vraća isti naziv i `begin_at = null`. | Broj takmičenja ostaje 1, poruka o uspješnom učitavanju. | **P5:** `1 → 2 → 4 → 5 → 6 → 8 → 9 → 10 → 12 → 13 → 8 → 15 → 16` |
| **TC-05** | `T05_PostojeciSaDatumom_NeDodajeDuplikat` | Postojeće takmičenje, API vraća isti naziv i datum. | Takmičenje se ne dodaje ponovo, postojeći podaci ostaju nepromijenjeni. | **P6:** `1 → 2 → 4 → 5 → 6 → 8 → 9 → 10 → 11 → 12 → 13 → 8 → 15 → 16` |
| **TC-06** | `T06_NovoTakmicenje_UspjesnoDodano` | Prazna baza, API vraća novo takmičenje sa nazivom, datumom i igrom. | Dodano jedno takmičenje sa ispravnim podacima, poruka o uspjehu i preusmjeravanje. | **P7:** `1 → 2 → 4 → 5 → 6 → 8 → 9 → 10 → 11 → 12 → 13 → 14 → 8 → 15 → 16` |
| **TC-07** | `T07_DvaNovaTakmicenja_ObaDodana` | API vraća dva nova takmičenja bez datuma. | Oba takmičenja dodana u bazu. | Loop coverage: `8 → (9 → 10 → 12 → 13 → 14 → 8) × 2 → 15` |
| **TC-08** | `T08_ViseTakmicenja_PreskacePostojece` | Jedno postojeće takmičenje u bazi, API vraća dva nova i jedno postojeće. | Ukupno tri takmičenja u bazi, bez duplikata postojećeg. | Tri iteracije petlje; obje grane čvora `13`: `13 → 14` i `13 → 8`. |
| **TC-09** | `T09_UslovPostojanjaTakmicenja` | Četiri kombinacije podudaranja naziva i datuma: `(T,T)`, `(T,F)`, `(F,T)`, `(F,F)`. | Broj takmičenja je 1 za `(T,T)`, odnosno 2 za ostale kombinacije. | Condition i MC/DC: složeni uslov u čvoru `12`, obje grane čvora `13`. |
| **TC-10** | `T10_NazivNull_KoristiNazivLige` | `name = null`, liga ima naziv `European League`. | Naziv dodanog takmičenja je `European League`. | Čvor `14`, operatori `??` i `?.`. |
| **TC-11** | `T11_NedostajuPodaci_KoristiZadaneVrijednosti` | `name = null`, `league = null`, `videogame = null`. | Naziv je `Esports Match`, igra je `Game`. | Čvor `14`, korištenje podrazumijevanih vrijednosti. |
| **TC-12** | `T12_ObjektiPostojeNaziviNull_ZadaneVrijednosti` | Objekti `league` i `videogame` postoje, ali su njihovi nazivi `null`; `name = null`. | Naziv je `Esports Match`, igra je `Game`. | Čvor `14`, dodatna provjera operatora `??` i `?.`. |
| **TC-13** | `T13_DatumNull_KoristiTrenutniDatum` | Novo takmičenje, `begin_at = null`. | Datum takmičenja odgovara vremenu izvršavanja metode. | Data flow: `9 → 10 → 12 → 13 → 14`. |
| **TC-14** | `T14_NeispravanDatum_PostavljaMinValue` | Novo takmičenje, neispravan format datuma. | Datum dobija vrijednost `DateTime.MinValue`, što predstavlja trenutno ponašanje metode. | Data flow: `9 → 10 → 11 → 12 → 13 → 14`. |
| **TC-15** | `T15_GranicaDatuma_BriseSamoProslaTakmicenja` | Takmičenja od jučer, danas i sutra; API vraća praznu listu. | Briše se samo jučerašnje takmičenje, preostala dva ostaju u bazi. | Granične vrijednosti u čvoru `1`; `2 → 3 → 4 → 5 → 6 → 7 → 16`. |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  ![Test Runner](dodatak_izvjestaju/Ajdin_Durmo/testovi.png)
  ![Code Coverage](dodatak_izvjestaju/Ajdin_Durmo/CodeCoverage.png)

<sub>Analizirana metoda ostvarila je 100% pokrivenosti linija koda pokretanjem isključivo pripadajućih white-box testova.</sub>
---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `BenchmarkDotNet`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[cfd1674]` | Početno stanje metode. | `73,49 ms` | `5,59 MB` | `13` | `45` |
| **1. Lazy evaluacija** | `[292f6a7]` | Poziv `DateTime.Now` izvršava se samo kada datum takmičenja nije dostavljen (`UcitajIzVanjskogSistema1`). | `70,76 ms` | `5,59 MB` | `13` | `45` |
| **2. Keširanje** | `[58ee45b]` | Postojeća takmičenja učitavaju se jednim upitom prije petlje, a provjera njihovog postojanja izvršava se u memoriji (`UcitajIzVanjskogSistema2`). | `33,17 ms` | `3,03 MB` | `13` | `44` |
| **3. Korištenje suplementarnog indeksa** | `[51f928d]` | Linearno pretraživanje liste zamijenjeno je pretraživanjem `HashSet` strukture prema kombinaciji naziva i datuma takmičenja (`UcitajIzVanjskogSistema3`). | `31,76 ms` | `3,01 MB` | `12` | `44` |

![Benchmark](dodatak_izvjestaju/Ajdin_Durmo/faza3-benchmark.png)
![Code Metrics](dodatak_izvjestaju/Ajdin_Durmo/faza3-metrics.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[7cd6685]`
 **Kratka analiza (maksimalno 4 rečenice):** `Primjenom tri tehnike code tuninga prosječno vrijeme izvršavanja metode smanjeno je sa 73,49 ms na 31,76 ms (56,78%), dok je količina alocirane memorije smanjena za 46,15%. Najveće poboljšanje ostvareno je primjenom keširanja, kojim su eliminisani pojedinačni upiti prema bazi podataka unutar petlje. Ciklomatska kompleksnost smanjena je sa 13 na 12, dok je indeks održavanja smanjen sa 45 na 44. Mjerenja su izvršena nad privremenom SQLite bazom uz simulirani odgovor vanjskog sistema, a funkcionalna ekvivalentnost optimizovanih verzija nije dodatno potvrđena testovima.`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[6328999]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract a Routine | Izdvojiti metodu | Brisanje prošlih takmičenja, komunikacija sa API-jem, kreiranje indeksa i dodavanje novih takmičenja izdvojeni su u zasebne metode. |
| **2.** | Replace a Magic Number with a Named Constant | Zamijeniti literal imenovanom konstantom | Zadani nazivi takmičenja i igre, kao i korisničke poruke, zamijenjeni su imenovanim konstantama. |
| **3.** | Rename a Variable | Preimenovati varijablu u jasniji naziv | Varijable podaci i item preimenovane su u takmicenjaSaApi i podatak. |
| **4.** | Replace an Expression with a Routine | Zamijeniti izraz metodom | Logika određivanja datuma i kreiranja objekta takmičenja izdvojena je u zasebne metode. |
| **5.** | Separate Query Operations from Modification Operations | Odvojiti operacije upita od operacija izmjene | Dohvatanje postojećih takmičenja i formiranje indeksa odvojeno je od dodavanja novih takmičenja u bazu. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `12` | `3` | `-9` |
| **Broj linija koda (LOC)** | `77` | `23` | `-54` |
| **Indeks održavanja (MI)** | `44` | `60` | `+16` |

 **Screenshot finalnog stanja Code Metrics alata:**
  ![Nakon refaktoringa](dodatak_izvjestaju/Ajdin_Durmo/refaktoring.png)

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `Refaktoringom je poboljšana čitljivost i organizacija koda izdvajanjem pojedinačnih odgovornosti u manje, jasno imenovane metode. Ciklomatska kompleksnost glavne metode smanjena je sa 12 na 3, broj linija koda sa 77 na 23, dok je indeks održavanja povećan sa 44 na 60. Kompleksnost je raspoređena između pomoćnih metoda, čime je olakšano razumijevanje, održavanje i buduće testiranje koda.`
