# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** [Nermin Hajradinović]
* **Broj indeksa:** [20038]
* **Tim / Grupa:** [1/3]
* **Analizirana metoda:** `RezervacijaController.UserCreate(...)` 


> **Napomena za studente:** Popunjavajte isključivo polja označena u uglastim zagradama `[...]`. Držite se ograničenja broja rečenica - duži generički tekstovi se neće čitati niti bodovati. Svi dokazi (slike, logovi) moraju biti commitovani u repozitorij u folderu `/dodatak_izvjestaju/ime_studenta`.

---

## 0. Proširenje metode

Nije bilo proširenja metoda.

## 1. McCabe metrika i kontrolni graf 

**Početni Git commit hash (baseline):** `[663c9bb]`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | `[11]` | `[15]` | `[IDE (Roslyn) broji i ?? (+1) te && unutar lambde, dok klasični McCabe ručno broji samo odluke u toku kontrole (11).]` |
| **Broj linija koda (LOC)** | - | `[60 (Source) / 36 (Executable)]` | - |
| **Indeks održavanja (MI)** | - | `[41]` | - |
| **Dubina nasljeđivanja / Coupling** | - | `[24]` | - |

### 1.2. Kontrolni graf i IDE Code Metrics
* **Rukom nacrtan kontrolni graf (CFG):** 
  *![Kontrolni dijagram](dodatak_izvjestaju/Nermin_Hajradinović/Kontrolni%20dijagram.jpg)*
* **Screenshot IDE Code Metrics alata:**
  *![Code Metrics](dodatak_izvjestaju/Nermin_Hajradinović/CodeMetrics1.PNG)*
**Raspisane putanje u kontrolnom grafu:**

Na osnovu nacrtanog kontrolnog grafa (sa $N = 24$ čvora, $E = 33$ grane i ciklomatskom kompleksnošću $V(G) = 11$), teoretski postoji **11 nezavisnih baznih putanja**, od kojih je **6 logički izvodljivo** (jer se ista promjenljiva `deviceType` ispituje dva puta u metodi — prvi put u čvorovima `2, 4, 6` za dohvatanje liste uređaja, a drugi put u čvorovima `15, 17, 19` za izračun cijene po satu).

### 1. Izvodljive nezavisne putanje (6 baznih putanja)

* **Putanja 1 (BP1 — `PC`, nijedan sat nije zauzet, `loyalty` zapis postoji):**
  * **Niz čvorova:** `1 → 2 → 3 → 8 → (9 → 10 → 11 → 13 → 8) × 13 → 14 → 15 → 16 → 21 → 22 → 24`
  * **Opis toka:** `deviceType == "PC"` (grane `2→3` i `15→16` su *true*); u petlji za sate `9..21` lista uređaja nije prazna (`10→11` *false*), broj zauzetih je manji od broja uređaja (`11→13` *false*), pa nijedan sat nije zauzet; korisnik ima `loyalty` zapis (`21→22` *true*).
  * **Testni slučaj:** `T02` (i `T01` za `datum == null` u čvoru `1`).

* **Putanja 2 (BP2 — `PC`, postoji zauzet sat gdje je `brojZauzetih >= Count`, `loyalty` postoji):**
  * **Niz čvorova:** `1 → 2 → 3 → 8 → [9 → 10 → 11 → 12 → 13 → 8] → 14 → 15 → 16 → 21 → 22 → 24` *(u preostalim iteracijama petlje ide grana `11 → 13 → 8`)*
  * **Opis toka:** `deviceType == "PC"`; u barem jednoj iteraciji petlje svi uređaji su zauzeti (`10→11` *false*, `11→12` *true*), pa se sat dodaje u `zauzetiSati` (čvor `12`).
  * **Testni slučaj:** `T03` (te `T08` za granične iteracije `sat = 9` i `sat = 21`, i `T09` za uslove unutar `Where` lambde u čvoru `9`).

* **Putanja 3 (BP3 — `PC`, `loyalty` zapis ne postoji):**
  * **Niz čvorova:** `1 → 2 → 3 → 8 → (9 → 10 → 11 → 13 → 8) × 13 → 14 → 15 → 16 → 21 → 23 → 24`
  * **Opis toka:** Isti tok za `PC`, ali u čvoru `21` uslov `loyalty != null` nije zadovoljen (`21→23` *false*), pa se dodjeljuje `0` bodova (čvor `23`).
  * **Testni slučaj:** `T07`.

* **Putanja 4 (BP4 — `PlayStation` uređaj):**
  * **Niz čvorova:** `1 → 2 → 4 → 5 → 8 → [9 → 10 → 11 → 12 → 13 → 8] → 14 → 15 → 17 → 18 → 21 → 23 → 24`
  * **Opis toka:** `deviceType == "PlayStation"` (grane `2→4` *false*, `4→5` *true*, te `15→17` *false*, `17→18` *true*).
  * **Testni slučaj:** `T04`.

* **Putanja 5 (BP5 — `XBox` uređaj):**
  * **Niz čvorova:** `1 → 2 → 4 → 6 → 7 → 8 → [9 → 10 → 11 → 12 → 13 → 8] → 14 → 15 → 17 → 19 → 20 → 21 → 23 → 24`
  * **Opis toka:** `deviceType == "XBox"` (grane `2→4` *false*, `4→6` *false*, `6→7` *true*, te `15→17` *false*, `17→19` *false*, `19→20` *true*).
  * **Testni slučaj:** `T05`.

* **Putanja 6 (BP6 — nepoznat tip uređaja / prazna lista uređaja, `uredjajIds.Count == 0`):**
  * **Niz čvorova:** `1 → 2 → 4 → 6 → 8 → (9 → 10 → 12 → 13 → 8) × 13 → 14 → 15 → 17 → 19 → 21 → 23 → 24`
  * **Opis toka:** Nijedan od `if / else if` uslova za tip uređaja nije ispunjen (`6→8` *false* i `19→21` *false*), lista `uredjajIds` ostaje prazna (`Count == 0`), pa se u svakoj od 13 iteracija petlje odmah izvršava skraćena (*short-circuit*) grana `10→12` (*true*) i svi sati `9..21` se označavaju kao zauzeti, dok je cijena `0`.
  * **Testni slučaj:** `T06` (i `T10` za slučaj kada je `deviceType == "PC"`, ali je tabela `PC` u bazi prazna pa takođe važi `10→12` *true*).

### 2. Neizvodljive putanje (preostalih 5 teoretskih baznih putanja)

Preostalih 5 putanja iz McCabe skupa od $V(G) = 11$ **nije moguće izvršiti** u praksi zbog logičkih zavisnosti između uslova u kodu:

* **4 putanje sa neusklađenim tipom uređaja:** kombinacije u kojima se u prvom `if` lancu izabere jedan uređaj (npr. `PC` u čvoru `2→3`), a u drugom `if` lancu drugi uređaj (npr. `PlayStation` u `17→18`, `XBox` u `19→20` ili nijedan u `19→21`), jer se vrijednost `deviceType` ne mijenja između ta dva bloka.
* **1 putanja sa `Count == 0` i `brojZauzetih >= Count` odvojeno:** uslov `uredjajIds.Count == 0` (čvor `10`) koristi *short-circuit* operator `||`, a i kada je lista prazna `brojZauzetih` je uvijek `0`, pa grana `10→11` nikada ne može biti *false* dok je `Count == 0`.

### 1.3. Diskusija kvaliteta koda

*Kratka analiza (maksimalno 3 rečenice):* Dobijena ciklomatska kompleksnost ($V(G) = 11$ ručno, odnosno $15$ u IDE alatu) svrstava metodu u zonu umjerenog rizika iznad preporučene granice od $10$, što direktno smanjuje testabilnost jer zahtijeva veliki broj testnih slučajeva za pokrivanje svih grana. Glavni uzrok ovakve kompleksnosti i nižeg indeksa održivosti ($MI = 41$, uz visok *Class Coupling* od $24$) jeste kršenje principa jedinstvene odgovornosti (SRP) i duplirana `if / else if` logika za provjeru `deviceType`, što dodatno stvara neizvodljive putanje i suvišan uslov u kodu. Zbog navedenog je metodu potrebno optimizovati i refaktorisati izdvajanjem poslovne logike u zasebne servisne metode kako bi se poboljšala čitljivost, održivost i jednostavnost jediničnog testiranja.

---

## 2. White-box testiranje

 **Git commit hash sa implementiranim testovima:** `[unijeti puni 40-znakovni hash nakon commit-a]`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje (ako nije primjenjiva) | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :---: |
| **Statement coverage** | `Da` | `/` (Pokriva svih 24 čvora kontrolnog grafa) | `T02`, `T03`, `T04`, `T05`, `T06` |
| **Branch (Decision) coverage** | `Da` | `/` (Pokriva obje grane svake od 10 odluka, uključujući i operator `??`) | `T01`, `T02`, `T03`, `T04`, `T05`, `T06`, `T07` |
| **Condition coverage** | `Da` | `/` (Pokriva uslove `A \|\| B` iz čvorova `10` i `11` te `&&` u `Where` lambdi) | `T03`, `T06`, `T09` |
| **MCDC coverage** | `Da` (djelimično) | `100% MC/DC nije dostižan jer je uslov Count == 0 suvišan (kad je Count == 0, brojZauzetih >= Count je uvijek tačno, pa par A=T, B=F ne postoji)` | `T03`, `T06` |
| **Loop coverage** | `Da` (fiksni broj iteracija) | `Petlja for (sat = 9; sat <= 21) uvijek ima tačno 13 iteracija (testira se izvršenje svih 13 iteracija i granice 9 i 21, bez testiranja promjenjivog broja iteracija)` | `T06`, `T08` |
| **Data flow coverage** | `Da` | `/` (Pokriva def-use putanje za promjenljive `cijenaPoSatu`, `uredjajIds` i `loyalty`) | `T02`, `T03`, `T04`, `T05`, `T06`, `T07`, `T10` |
| **Path coverage** | `Da` (bazne putanje) | `Od V(G) = 11 teoretskih McCabe baznih putanja izvodljivo je 6 (5 je neizvodljivo zbog duplirane provjere deviceType i suvišnog uslova Count == 0)` | `T02`, `T03`, `T04`, `T05`, `T06`, `T07` |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| **TC-01** | `T01_DatumNull_KoristiDanasnjiDatum` | `datum = null` (ostalo default: `deviceType = "PC"`, `selectedHour = null`) | `ViewBag.OdabraniDatum == DateTime.Today` | Čvor `1` (lijeva strana operatora `??` je `null`), grane `2→3`, `15→16`, `21→23` |
| **TC-02** | `T02_PC_BezRezervacija_NemaZauzetihSati_CijenaIBodoviPostavljeni` | `datum = 2026-12-20`, `deviceType = "PC"`, `selectedHour = 14`; u bazi 2 PC uređaja (`cijena = 5`), bez rezervacija, loyalty `120` bodova | `ZauzetiSati` prazna lista (`Count == 0`), `CijenaPoSatu == 5.0`, `LoyaltyPoints == 120`, `PointsPerKM == 50`, `SelectedDeviceType == "PC"`, `SelectedHour == 14` | **BP1:** `1 → 2 → 3 → 8 → (9 → 10 → 11 → 13 → 8)×13 → 14 → 15 → 16 → 21 → 22 → 24` |
| **TC-03** | `T03_PC_SviUredjajiZauzetiUSatu10_Sat10Zauzet_Sat11Slobodan` | `datum = 2026-12-20`, `deviceType = "PC"`; 2 PC uređaja, rezervacije za oba u satu `10-11` i za 1 uređaj u satu `11-12` | `ZauzetiSati` sadrži samo `{ 10 }` (sat `11` ostaje slobodan) | **BP2** + Condition (`A=F, B=T` u satu 10; `A=F, B=F` u satu 11): `1 → 2 → 3 → 8 → [9 → 10 → 11 → 12 → 13 → 8] → 14 → 15 → 16 → 21 → 23 → 24` |
| **TC-04** | `T04_PlayStation_JedanUredjajZauzetUSatu12_CijenaPS` | `datum = 2026-12-20`, `deviceType = "PlayStation"`; 1 PS uređaj (`cijena = 8`), rezervisan `12-13` | `ZauzetiSati` sadrži `{ 12 }`, `CijenaPoSatu == 8.0` | **BP4** (odluke `2→4` *false*, `4→5` *true*, `15→17` *false*, `17→18` *true*): `1 → 2 → 4 → 5 → 8 → [9 → 10 → 11 → 12 → 13 → 8] → 14 → 15 → 17 → 18 → 21 → 23 → 24` |
| **TC-05** | `T05_XBox_JedanUredjajZauzetUSatu15_CijenaXBox` | `datum = 2026-12-20`, `deviceType = "XBox"`; 1 XBox uređaj (`cijena = 7`), rezervisan `15-16` | `ZauzetiSati` sadrži `{ 15 }`, `CijenaPoSatu == 7.0` | **BP5** (odluke `6→7` *true*, `19→20` *true*): `1 → 2 → 4 → 6 → 7 → 8 → [9 → 10 → 11 → 12 → 13 → 8] → 14 → 15 → 17 → 19 → 20 → 21 → 23 → 24` |
| **TC-06** | `T06_NepoznatUredjaj_PrazanSpisak_SviSatiZauzeti_CijenaNula` | `datum = 2026-12-20`, `deviceType = "Switch"` | `ZauzetiSati` sadrži sve sate `9..21` (13 sati), `CijenaPoSatu == 0.0` | **BP6** + Loop (svih 13 iteracija) + Condition (`A=T`, *short-circuit* `10→12`): `1 → 2 → 4 → 6 → 8 → (9 → 10 → 12 → 13 → 8)×13 → 14 → 15 → 17 → 19 → 21 → 23 → 24` |
| **TC-07** | `T07_BezLoyaltyZapisa_BodoviNula` | `datum = 2026-12-20`, `deviceType = "PC"`; 1 PC uređaj, bez `LoyaltyProgram` zapisa za korisnika | `ViewBag.LoyaltyPoints == 0` | **BP3** (grana `21→23` *false* kada je `loyalty == null`): `1 → 2 → 3 → 8 → (9 → 10 → 11 → 13 → 8)×13 → 14 → 15 → 16 → 21 → 23 → 24` |
| **TC-08** | `T08_GraniceNiza_Sat9I21Zauzeti_Sat22Ignorisan` | `datum = 2026-12-20`, `deviceType = "PC"`; 1 PC uređaj, rezervacije `9-10`, `21-22` i `22-23` | `ZauzetiSati` sadrži `{ 9, 21 }` (sat `22` je van opsega petlje i ignoriše se) | Loop boundary (prva iteracija `sat = 9` i zadnja `sat = 21`, grana `11→12` *true* na granicama, zatim izlaz `8→14`) |
| **TC-09** | `T09_UslovRezervacije_Sat9` | `datum = 2026-12-20`, `deviceType = "PC"`; 1 PC uređaj, parametrizovani ulazi za rezervaciju (`8-9`, `10-11`, `8.5-9.5`, `9-10` aktivna, `9-10` otkazana) | Sat `9` je zauzet samo za preklapanja sa aktivnim statusom (`8.5-9.5` i `9-10`), slobodan na granicama i za otkazanu rezervaciju | Condition coverage nad `&&` uslovima u `Where` lambdi unutar čvora `9` (grane `11→12` *true* i `11→13` *false*) |
| **TC-10** | `T10_PCTabelaPrazna_CijenaNula_SviSatiZauzeti` | `datum = 2026-12-20`, `deviceType = "PC"`; prazna `PC` tabela u bazi | `CijenaPoSatu == 0.0`, `ZauzetiSati.Count == 13` | Data flow (def-use za `cijenaPoSatu` i `uredjajIds`): `1 → 2 → 3 → 8 → (9 → 10 → 12 → 13 → 8)×13 → 14 → 15 → 16 → 21 → 23 → 24` |

### 2.3. Dokaz izvršavanja i pokrivenosti
 **Screenshot Test Runner-a i Code Coverage alata:**
  ![Testovi](dodatak_izvjestaju/Nermin_Hajradinović/Testovi2.PNG)
  ![Pokrivenost](dodatak_izvjestaju/Nermin_Hajradinović/Pokrivenost2.PNG)

---

## 3. Code Tuning (Optimizacija performansi)

 **Alat korišten za mjerenje:** `[npr. BenchmarkDotNet / Stopwatch (navesti broj iteracija)]`


### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja ($\mu s$ / $ms$) | Alocirana memorija (B / KB) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | :---: | :---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `[7bbe1d4]` | Početno stanje metode | `[2650,0 µs]` | `[188,18 KB]` | `[15]` | `[41]` |
| **1. Prekid provjere čim je rezultat poznat** | `[17ac223]` | Ako nema uređaja, svi sati se označe zauzetim bez upita u petlji, a redundantni uslov `Count == 0` je izbačen iz petlje (`UserCreate1`). | `[2707,0 µs]` | `[188,18 KB]` | `[15]` | `[41]` |
| **2. Izmještanje invarijanti iz petlje** | `[40d4ccf]` | Izrazi `odabraniDatum.Date`, `uredjajIds.Count` i status rezervacije računaju se jednom izvan petlje, a lista ima unaprijed rezervisan kapacitet 13 (`UserCreate2`). | `[2795,7 µs]` | `[189,80 KB]` | `[15]` | `[40]` |
| **3. Lookup tabela umjesto if/else if** | `[7529fa7]` | Dva lanca `if/else if` zamijenjena su rječnikom koji jednim upitom vraća ID i cijenu uređaja (`UserCreate3`). | `[2673,7 µs]` | `[185,09 KB]` | `[12]` | `[44]` |
| **4. Jedan upit umjesto 13 u petlji** | `[5072eb8]` | Rezervacije za cijeli dan dohvaćaju se jednim upitom, a zauzetost sata se broji u memoriji (`UserCreate4`). | `[793,8 µs]` | `[145,59 KB]` | `[13]` | `[42]` |

### 3.2. Diskusija (Performanse vs. Kvalitet koda)
 **Git commit hash sa implementiranim promjenama:** `[03c8815]`

 **Kratka analiza (maksimalno 4 rečenice):** `[Tuninzi 1–3 nisu značajno promijenili brzinu ni memoriju (tuning 2 je izmjeren čak oko 6% sporije), dok je tuning 4 skratio vrijeme izvršavanja za oko 70% i smanjio alokacije za oko 23% u odnosu na baseline, jer je 13 upita u petlji zamijenjeno jednim upitom. McCabe složenost ostala je 15 u prva dva tuninga jer broj grananja u kodu nije smanjen, a u tuningu 3 pala je na 12 zamjenom if/else if lanaca rječnikom, što je uz kraći kod podiglo MI sa 40 na 44. U tuningu 4 složenost je porasla na 13, a MI pao na 42, vjerovatno zbog dodatne logike za brojanje zauzetosti u memoriji i većeg broja linija koda. Ukupno gledano, tuning 4 donio je najbolji kompromis, jer uz veliko ubrzanje ima nižu složenost (13 naspram 15) i nešto viši MI (42 naspram 41) od početne metode.]`

---

## 4. Refaktoring

 **Finalni Git commit hash (nakon refaktoringa):** `[unijeti hash]`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | `[Replace Magic Number with Named Constant]` | `[Zamijeniti magični broj imenovanom konstantom]` | `[Brojevi 9, 21 i 50 zamijenjeni konstantama PocetniSat, ZavrsniSat i BodovaPoKM]` |
| **2.** | `[Extract Method]` | `[Izdvojiti dio koda u novu rutinu]` | `[Učitavanje uređaja, računanje zauzetih sati, dohvat rezervacija i loyalty bodova izdvojeni u zasebne metode]` |
| **3.** | `[Decompose Conditional]` | `[Premjestiti složeni logički izraz u imenovanu funkciju]` | `[Provjera zauzetosti sata izdvojena u metodu JeSatZauzet]` |
| **4.** | `[Simplify Expression]` | `[Pojednostaviti izraz]` | `[Ternarni izraz za loyalty bodove zamijenjen operatorima ?. i ??]` |
| **5.** | `[Table-Driven Method]` | `[Zamijeniti uslovnu logiku tabelom]` | `[Zadržana tabela UcitavanjeUredjaja iz tuninga 3, koja zamjenjuje if/else if lance]` |
| **6.** | `[Separate Responsibilities]` | `[Jedna rutina, jedna odgovornost]` | `[ViewBag dodjele premještene u metodu PopuniViewBag]` |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | `[13]` | `[2]` | `[-11]` |
| **Broj linija koda (LOC)** | `[56]` | `[15]` | `[-41]` |
| **Indeks održavanja (MI)** | `[42]` | `[61]` | `[+19]` |

 **Screenshot finalnog stanja Code Metrics alata:**
  ![Metrike nakon refaktoringa](dodatak_izvjestaju/Nermin_Hajradinović/Metrike4.PNG)

### 4.3. Zaključak o refaktoringu
**Kratka analiza (maksimalno 3 rečenice):** `[Refaktoring je poboljšao čitljivost jer je velika metoda podijeljena na manje, jasno imenovane metode s jednom odgovornošću, a magični brojevi zamijenjeni su konstantama. U glavnoj metodi V(G) je pao sa 13 na 2, broj linija sa 56 na 15, a MI porastao sa 42 na 61 u odnosu na UserCreate4. Ukupna složenost svih metoda (22) veća je nego prije, ali je raspoređena tako da nijedna nema V(G) veći od 4, što olakšava testiranje i održavanje.]`