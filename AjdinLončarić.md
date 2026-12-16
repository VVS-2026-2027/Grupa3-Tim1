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
| **Ciklomatska kompleksnost ($V(G)$)** | `[21]` | `[31]` | `[IDE (Roslyn) broji i ?? (+1) te && unutar lambde, dok klasični McCabe ručno broji samo odluke u toku kontrole (21).]` |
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

 **Git commit hash sa implementiranim testovima:** `[unijeti hash]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) |Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `[Da/Ne]` | `[npr. /]` |  
| **Branch (Decision) coverage** | `[Da/Ne]` | `[npr. /]` |  |
| **Condition coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **MCDC coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **Loop coverage** | `[Da/Ne]` | `[npr. Nema petlji]` | |
| **Data flow coverage** | `[Da/Ne]` | `[npr. Nema složenih uslova ili primijenjeno]` | |
| **Path coverage** | `[Da/Ne]` | `[npr. Beskonačan broj puteva zbog petlje]` |  |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `NazivTesta_1` | `[ulaz]` | `[izlaz]` | `[npr. 1 -> 2 -> 4 -> 8]` |
| **TC-02** | `NazivTesta_2` | `[ulaz]` | `[izlaz]` | `[npr. 1 -> 2 -> 3 -> 5 -> 8]` |
| **TC-03** | `[...]` | `[...]` | `[...]` | `[...]` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  `(slika)`

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `[npr. BenchmarkDotNet / Stopwatch (navesti broj iteracija)]`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[hash]` | Početno stanje metode | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **1. [Naziv tehnike 1]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **2. [Naziv tehnike 2]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |
| **3. [Naziv tehnike 3]** | `[hash]` | `[šta je urađeno]` | `[vrijeme]` | `[memorija]` | `[broj]` | `[broj]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[unijeti hash]`
 **Kratka analiza (maksimalno 4 rečenice):** `[Prokomentarisati utjecaj tuninga na brzinu/memoriju i objasniti zašto je došlo do promjene McCabe metrike i Indeksa održavanja.]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `[npr. Extract Method]` | `[npr. Stavka 4 - Preduga metoda]` | `[Izdvojen blok za validaciju u zasebnu metodu]` |
| **2.** | `[npr. Replace Magic Number]` | `[npr. Stavka 12 - Magični brojevi]` | `[Uvedene konstante za koeficijente]` |
| **3.** | `[...]` | `[...]` | `[...]` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[broj]` | `[broj]` | `[npr. -4]` |
| **Broj linija koda (LOC)** | `[broj]` | `[broj]` | `[npr. -12]` |
| **Indeks održavanja (MI)** | `[broj]` | `[broj]` | `[npr. +15]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  `(slika)`

### 4.3. Zaključak o refaktoringu
 **Kratka analiza (maksimalno 3 rečenice):** `[Kako je refaktoring utjecao na čitljivost i metrike?]`
