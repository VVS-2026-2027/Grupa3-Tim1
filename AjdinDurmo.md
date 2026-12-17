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
* **Raspisane putanje u kontrolom grafu:** *(Iz nacrtanog kontrolnog grafa raspisati sve moguće putanje izvršenja koda na osnovu kojih će u nastavku biti kreirani testni slučajevi)*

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
