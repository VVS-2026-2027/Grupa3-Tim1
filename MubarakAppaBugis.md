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
