# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Mubarak Appa Bugis
* **Broj indeksa:** 19938
* **Tim / Grupa:** 1 / 3
* **Analizirana metoda:** [`HomeController.Index()`](Aplikacija/Aplikacija/Controllers/HomeController.cs)

## 0. Proširenje metode

Proširenje nije potrebno. Šest `if` naredbi i jedna `foreach` petlja daju $V(G) = 7 + 1 = 8$.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit (baseline)** `5749256`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručno | Code Metrics | Napomena |
| :--- | ---: | ---: | :--- |
| Ciklomatska kompleksnost | 8 | 23 | U grafu je svaki složeni uslov jedna odluka. IDE dodatno broji 13 logičkih operatora te `?.` i `??`. |
| Broj linija (LOC) | – | 89 | 38 izvršnih linija |
| Indeks održavanja (MI) | – | 39 | |
| Dubina nasljeđivanja / Coupling | – | 3 / 32 | Dubina se odnosi na klasu, coupling na metodu. |

### 1.2. Kontrolni graf i IDE Code Metrics

**Rukom nacrtan kontrolni graf (CFG)**

![Kontrolni graf metode Index](dodatak_izvjestaju/Mubarak_Appa_Bugis/kontrolnigraf.png)

**Legenda numerisanih krugova**

| Čvor | Radnja |
| :---: | :--- |
| 1 | Početak metode `Index()`. |
| 3 | Učitavanje korisnika i priprema prazne liste čekanja. |
| 5 | Dohvat uloga korisnika iz trenutne iteracije. |
| 7 | Dodavanje korisnika na listu čekanja i povratak na čvor 4. |
| 8 | Predaja liste prikazu kroz `ViewBag.PendingUsers`. |
| 10 | Dohvat profila i statusa članarine prijavljenog korisnika. |
| 12 | Dohvat bodova ili dodjela nule ako zapis ne postoji. |
| 13 | Provjera ima li korisnik aktivnu sesiju. |
| 15 | Dohvat do 10 najnovijih narudžbi iz aktivnih sesija. |
| 16 | Dohvat takmičenja s datumom prije današnjeg dana. |
| 18 | Brisanje prošlih takmičenja i snimanje promjena. |
| 19 | Dohvat do 10 narednih takmičenja, uključujući današnja, i povratak prikaza. |

Za 19 čvorova i 25 grana vrijedi $V(G) = E - N + 2 = 25 - 19 + 2 = 8$.

![Početne metrike](dodatak_izvjestaju/Mubarak_Appa_Bugis/CodeMetrics-pocetne.png)

**Bazne putanje**

| Putanja | Čvorovi | Slučaj |
| :--- | :--- | :--- |
| P1 | 1→2→9→14→16→17→19 | Gost bez brisanja |
| P2 | 1→2→9→14→16→17→18→19 | Gost uz brisanje |
| P3 | 1→2→9→14→15→16→17→19 | Zaposlenik |
| P4 | 1→2→3→4→8→9→14→15→16→17→19 | Administrator, prazna lista |
| P5 | 1→2→3→4→5→6→4→8→9→14→15→16→17→19 | Korisnik preskočen |
| P6 | 1→2→3→4→5→6→7→4→8→9→14→15→16→17→19 | Korisnik dodan na čekanje |
| P7 | 1→2→9→10→11→13→14→16→17→19 | Član bez aktivne članarine |
| P8 | 1→2→9→10→11→12→13→14→16→17→19 | Član s aktivnom članarinom |

### 1.3. Diskusija kvaliteta koda

Metoda obrađuje više uloga i briše prošla takmičenja, što otežava održavanje (MI 39). Za testiranje svih grana treba mijenjati uloge korisnika i stanje baze.

---

## 2. White-box testiranje

**Git commit s [testovima](Aplikacija/Aplikacija.Tests/Controllers/IndexWhiteBoxTestovi.cs)** `0af3a66`

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

| Tehnika | Primjenjiva | Primjer | Naziv testa |
| :--- | :---: | :--- | :--- |
| Statement | Da | Dodavanje i brisanje | `Admin_DodajeJednog`, `Gost_BrisanjeISortiranje` |
| Branch / Decision | Da | Oba ishoda čvora 17 | `Gost_BezTakmicenja`, `Gost_BrisanjeISortiranje` |
| Condition | Da | Vlasnik, status, početak i kraj sesije | `User_UsloviSesije` |
| MC/DC | Da | Na čvoru 6 mijenja se samo članarina ili samo uloga. | `Admin_DodajeJednog`, `Admin_PreskaceJednog` |
| Loop | Da | 0, 1 i 3 prolaza | `Admin_NulaKorisnika`, `Admin_DodajeJednog`, `AdminIUser_ViseProlaza` |
| Data flow | Da | Lista nastaje u 3, puni se u 7 i koristi u 8. | `AdminIUser_ViseProlaza` |
| Path | Ne u potpunosti | Broj prolaza kroz petlju nije ograničen. Pokriveno je osam baznih putanja. | TC-01 do TC-08 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

| ID | Naziv testa | Ulaz | Očekivani rezultat | Putanja / čvorovi |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | `Gost_BezTakmicenja` | Gost, prazna baza | Prazna lista, bez snimanja | P1 |
| TC-02 | `Gost_BrisanjeISortiranje` | Takmičenja od dana −1 do +11 | Briše jučerašnje, vraća dane 0–9 | P2 |
| TC-03 | `Radnik_SamoDesetNajnovijih` | Employee, 11 važećih i 3 nevažeće narudžbe | Deset najnovijih važećih | P3 |
| TC-04 | `Admin_NulaKorisnika` | Administrator, nema korisnika | Obje liste prazne | P4 |
| TC-05 | `Admin_PreskaceJednog` | Aktivan User ili neaktivan Employee | Lista čekanja prazna | P5 |
| TC-06 | `Admin_DodajeJednog` | Neaktivan User | Jedan korisnik na čekanju | P6 |
| TC-07 | `User_BezClanarineSaSesijom` | Neaktivan član, sesija traje | Bez prikaza bodova, sesija aktivna | P7 |
| TC-08 | `User_BodoviIliNula` | Aktivan član sa zapisom o bodovima ili bez njega | 75 ili 0 bodova | P8 |
| TC-09 | `BezIdentiteta_PreskaceUloge` | Bez identiteta | Samo takmičenja | P1 |
| TC-10 | `BezPrijave_IgnoriseUlogu` | Uloga bez prijave | Samo takmičenja | P1 |
| TC-11 | `Prijavljen_BezUloga` | Prijavljen bez uloga | Samo takmičenja | P1 |
| TC-12 | `AdminIUser_ViseProlaza` | Administrator i User, tri korisnika i prošlo takmičenje | Dva na čekanju, neaktivna članarina, prazne narudžbe i jedno snimanje | 6→4, 7→4, 11→13, 15, 18 |
| TC-13 | `User_UsloviSesije` | Četiri uslova sesije | Aktivna samo ako vrijede sva četiri | P7, 13 |
| TC-14 | `User_NedostajeProfil` | ID bez profila | `NullReferenceException` | Prekid u 10 |
| TC-15 | `Gost_GreskaSnimanja` | Greška pri snimanju brisanja | `DbUpdateException`, zapis ostaje | Prekid u 18 |

### 2.3. Dokaz izvršavanja i pokrivenosti

Iz 15 testnih metoda dobijena su 23 uspješna izvršenja. Za `Index` je pokriveno 100% blokova i linija.

![Test Explorer](dodatak_izvjestaju/Mubarak_Appa_Bugis/TestExplorer.png)

![Code Coverage za Index](dodatak_izvjestaju/Mubarak_Appa_Bugis/CodeCoverage.png)

---

## 3. Code Tuning (Optimizacija performansi)

Za mjerenje su korišteni [BenchmarkDotNet i MemoryDiagnoser](dodatak_izvjestaju/Mubarak_Appa_Bugis/BenchmarkFinalni.md) u konfiguraciji Release nad SQLite bazom u memoriji sa 100 korisnika. Nakon 12 serija zagrijavanja mjereno je 20 × 256 poziva po verziji za korisnika s ulogama Administrator i User.

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

| Faza | Git commit | Izmjena | Vrijeme | Alocirana memorija | V(G) | MI |
| :--- | :--- | :--- | ---: | ---: | ---: | ---: |
| `Index` | `57758fe` | Početna metoda | 6,855 ms | 1.841,76 KB | 23 | 39 |
| `Index1` | `feb1e5b` | Filtriranje neaktivnih članova prije čitanja uloga | 4,013 ms | 1.046,23 KB | 22 | 39 |
| `Index2` | `53ff5a7` | Jedan upit sa spajanjem tabela umjesto upita u petlji | 1,401 ms | 349,63 KB | 20 | 38 |
| `Index3` | `656a3cb` | `AsNoTracking()` za podatke koji se samo prikazuju | 1,138 ms | 236,45 KB | 20 | 38 |

![Metrike nakon svake optimizacije](dodatak_izvjestaju/Mubarak_Appa_Bugis/CodeMetrics-tuning.png)

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit nakon tuninga** `656a3cb`

Na ovom skupu podataka vrijeme se smanjilo za 83,4%, a alokacije za 87,2%. Rano filtriranje je smanjilo broj upita, spajanje tabela uklonilo je petlju, a `AsNoTracking()` smanjio je trošak praćenja podataka. Uklanjanjem petlje i uslova u njoj V(G) je pao sa 23 na 20. Složeniji upit povećao je broj izvršnih linija sa 38 na 42, a MI je pao sa 39 na 38.

---

## 4. Refaktoring

**Git commit nakon [refaktoringa](Aplikacija/Aplikacija/Controllers/HomeController_IndexVarijante.cs)** `0013e49`

### 4.1. Pregled refaktoring koraka po checklisti

| Br. | Tehnika | Stavka iz checkliste (Predavanje 8-1) | Promjena |
| :---: | :--- | :--- | :--- |
| 1 | Extract Method | Routine Level – Extract a routine | Obrada uloga i upiti izdvojeni u šest metoda. |
| 2 | Replace Magic Number | Data Level – Replace a magic number with a named constant | Broj 10 zamijenjen konstantom `BrojZapisaNaPocetnoj`. |
| 3 | Decompose Boolean Expression | Statement Level – Decompose a boolean expression | Prijava se provjerava jednom prije provjera uloga. |
| 4 | Introduce Intermediate Variable | Data Level – Introduce an intermediate variable | `administrator` čuva rezultat provjere uloge. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

| Metrika | `Index3` | `Index4` | Promjena |
| :--- | ---: | ---: | ---: |
| Ciklomatska kompleksnost | 20 | 3 | −17 |
| Broj linija koda | 83 | 12 | −71 |
| Indeks održavanja | 38 | 72 | +34 |

![Metrike nakon refaktoringa](dodatak_izvjestaju/Mubarak_Appa_Bugis/CodeMetrics-finalne.png)

### 4.3. Zaključak o refaktoringu

Izdvajanje upita skratilo je glavnu metodu na 12 linija i povećalo MI na 72. Dio složenosti prešao je u pomoćne metode, a [ista 23 testa prolaze na svih pet verzija](dodatak_izvjestaju/Mubarak_Appa_Bugis/TestExplorer-regresija.png).
