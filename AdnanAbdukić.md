# Izvještaj – Projektni zadatak II (Verifikacija i validacija softvera)

* **Ime i prezime studenta:** Adnan Abdukić
* **Broj indeksa:** 19859
* **Tim / Grupa:** Tim 1 / Grupa 3
* **Analizirana metoda:** `PricingService.IzracunajCijenu()`

---

## 0. Proširenje metode

Prvobitna metoda je pozivala `ProvjeriUlaz`, množila trajanje sesije satnicom i zaokruživala iznos. Kako u samoj metodi nije bilo grananja ni petlje, njena ciklomatska kompleksnost bila je 1.

Proširio sam obračun tako da aktivni članovi imaju 20 % popusta na dio sesije između 09:00 i 12:00 svakog dana. Provjere intervala i satnice premjestio sam u metodu, a za satnicu 0 uveo sam rani povratak. Petlja `while` za svaki dan određuje presjek sesije s jutarnjim terminom. Metoda sabira trajanja pozitivnih presjeka za aktivnog člana i zaokružuje samo konačnu cijenu na dvije decimale. Poziv s tri argumenta i dalje obračunava punu cijenu jer je zadana vrijednost parametra `clanarinaAktivna` jednaka `false`.

## 1. McCabe metrika i kontrolni graf

**Početni Git commit hash (baseline):** `b63acd4` · [Proširena metoda](Aplikacija/Aplikacija/Models/PricingService.cs)

**Commit s kontrolnim grafom i početnim metrikama:** `fbc2578`

### 1.1. Poređenje ručnog proračuna i IDE alata

| Metrika | Ručni proračun | Rezultat IDE alata (Code Metrics) | Napomena / Razlika |
| :--- | :---: | :---: | :--- |
| **Ciklomatska kompleksnost ($V(G)$)** | 8 | 9 | Graf prikazuje jednu odluku u čvoru 15. Alat zasebno broji provjere povezane operatorom `&&`. |
| **Broj linija koda (LOC)** | – | 32 | Od toga je 17 izvršnih linija. |
| **Indeks održavanja (MI)** | – | 52 | Vrijednost za proširenu metodu. |
| **Dubina nasljeđivanja / Coupling** | – | 1 / 8 | Dubina nasljeđivanja odnosi se na klasu `PricingService`, a vrijednost 8 na povezanost analizirane metode s drugim klasama. |

### 1.2. Kontrolni graf i IDE Code Metrics

**Rukom nacrtan kontrolni graf (CFG)**

![Kontrolni graf metode IzracunajCijenu](dodatak_izvjestaju/Adnan_Abdukić/KontrolniGraf.jpg)

[Digitalni prikaz grafa sa svim strelicama](dodatak_izvjestaju/Adnan_Abdukić/GrafDigitalni.png)

**Ručni proračun**

Graf ima jedan ulaz (1) i zajednički izlaz (19). Iz čvorova 2, 4, 6, 9, 11, 13 i 15 izlaze po dvije grane. Iz još 11 čvorova izlazi po jedna grana, a iz čvora 19 nijedna. U broj grana ulazi i prijelaz `16 → 17` jer nakon upisa trajanja petlja prelazi na sljedeće jutro.

- Broj čvorova je $N = 19$.
- Broj grana je $E = 7 \cdot 2 + 11 = 25$.
- Broj povezanih komponenti je $P = 1$.

$$V(G) = E - N + 2P = 25 - 19 + 2 \cdot 1 = 8$$

U izrazu `clanarinaAktivna && od < doKada` program provjerava drugi uslov samo ako je prvi tačan. Ako čvor 15 podijelim na **15a** (aktivno članstvo) i **15b** (pozitivan presjek), iz 15a se ide u 15b ili 17, a iz 15b u 16 ili 17. Tako se dobije jedan dodatni čvor i dvije dodatne grane pa je $V(G) = 27 - 20 + 2 = 9$, što odgovara rezultatu alata.

**Screenshot IDE Code Metrics alata**

![Početne metrike klase i metode u Visual Studiju](dodatak_izvjestaju/Adnan_Abdukić/PocetneMetrike.webp)

[Red analizirane metode](dodatak_izvjestaju/Adnan_Abdukić/Metrike0.png)

**Raspisane putanje u kontrolnom grafu**

Osam baznih putanja odnosi se na ručno nacrtani graf. Svaka sljedeća putanja uvodi barem jednu prethodno neiskorištenu granu.

| Putanja | Čvorovi | Test |
| :---: | :--- | :---: |
| P1 | `1→2→3→19` | TC-01 |
| P2 | `1→2→4→5→19` | TC-02 |
| P3 | `1→2→4→6→7→19` | TC-03 |
| P4 | `1→2→4→6→8→9→18→19` | TC-04 |
| P5 | `1→2→4→6→8→9→10→11→13→15→17→9→18→19` | TC-05 |
| P6 | `1→2→4→6→8→9→10→11→12→13→15→17→9→18→19` | TC-06 |
| P7 | `1→2→4→6→8→9→10→11→13→14→15→17→9→18→19` | TC-07 |
| P8 | `1→2→4→6→8→9→10→11→13→15→16→17→9→18→19` | TC-08 |

P1–P3 završavaju prije petlje. Ostale putanje počinju sa `1→2→4→6→8→9`, nakon čega se blok `10→11→(12)→13→(14)→15→(16)→17→9` izvršava nula ili više puta, a izlaz iz 9 vodi u `18→19`. Čvorovi u zagradama označavaju korekciju početka, korekciju kraja i upis pozitivnog trajanja za člana. Time su obuhvaćene i putanje koje prolaze kroz više jutara.

Kada se uslov u čvoru 15 razdvoji, TC-05 prolazi kroz `15a→17`, a TC-08 kroz `15a→15b→16→17`. **Deveta nezavisna putanja** u tom modelu je TC-09, odnosno `1→2→4→6→8→9→10→11→12→13→15a→15b→17→9→18→19`. Član počinje tačno u podne pa je presjek prazan.

### 1.3. Diskusija kvaliteta koda

**Kratka analiza (maksimalno 3 rečenice)**

Vrijednost $V(G)=9$ pokazuje da testovi moraju obuhvatiti i rane izlaske i različite načine obračuna popusta. Metoda ima MI od 52, a održavanje otežava to što se u istoj metodi provjeravaju ulazi, određuje presjek i obračunava cijena. Metoda je pogodna za izolovano testiranje jer svi podaci dolaze kroz parametre, pa se granice u 09:00 i 12:00 mogu ponoviti bez oslanjanja na sistemski sat.

---

## 2. White-box testiranje

**Git commit hash sa implementiranim testovima:** `bd1eed3` · [Izvorni kod testova](Aplikacija/Aplikacija.Tests/Services/IzracunajCijenuWhiteBoxTestovi.cs)

### 2.1. Primijenjene tehnike i pokrivenost (Code Coverage)

Oznake TC u tabeli odgovaraju punim nazivima metoda u odjeljku 2.2. Za odluku u čvoru 15 vrijedi `A && B`, gdje je `A = clanarinaAktivna`, a `B = od < doKada`.

| Tehnika testiranja | Primjenjiva? (Da/Ne) | Obrazloženje | Naziv unit test metoda u kodu |
| :--- | :---: | :--- | :--- |
| **Statement coverage** | Da | Izvršavaju se oba izuzetka, povratak nule, obje korekcije granica, upis, sabiranje i povratak cijene. | TC-01 – TC-08 |
| **Branch (Decision) coverage** | Da | Oba ishoda odluka u čvorovima 2, 4, 6, 9, 11, 13 i 15, uključujući kratki spoj. | TC-01 – TC-09 |
| **Condition coverage** | Da | Oba uslova imaju tačan i netačan ishod. Kada je A netačan, drugi se operand preskače. | TC-05, TC-08, TC-09, TC-10 |
| **MCDC coverage (MC/DC)** | Da | TC-05 i TC-08 izdvajaju utjecaj A pri pozitivnom presjeku. TC-08 i TC-09 izdvajaju utjecaj B pri aktivnom članstvu. | TC-05, TC-08, TC-09 |
| **Loop coverage** | Da | Petlja se izvršava 0, 1, 2, 3 i 30 puta. | TC-04, TC-08, TC-12, TC-13, TC-18 |
| **Data flow coverage** | Da | Lista nastaje u 8, opcionalno se dopunjava u 16 i sabira u 18. TC-17 provjerava preskočen upis u prvom i izvršen upis u drugom prolazu. | TC-04, TC-11, TC-12, TC-17 |
| **Path coverage** | Djelimično | Pokrivene su bazne putanje i odabrana ponavljanja petlje. Iscrpno testiranje svih trajanja i kombinacija prolaza nije praktično. | TC-01 – TC-09, TC-12, TC-13, TC-17, TC-18 |

### 2.2. Dizajnirani testni slučajevi (Pregled)

Ulazi su početak i kraj sesije, satnica u KM i status članstva. D označava 4. maj 2026. godine, a D+1 naredni dan. Svi iznosi su u KM.

| ID testa | Naziv unit test metode u kodu | Ulazni parametri | Očekivani izlaz / ponašanje | Koju granu / putanju pokriva (čvorovi sa CFG-a) |
| :--- | :--- | :--- | :--- | :--- |
| TC-01 | `TC01_IstiTrenutak` | 10:00 – 10:00, 10, da | `ArgumentException` za interval | P1 |
| TC-02 | `TC02_NegativnaSatnica` | 09:00 – 10:00, -1, da | `ArgumentException` za satnicu | P2 |
| TC-03 | `TC03_Besplatno` | 09:00 – 10:00, 0, da | 0,00 | P3 |
| TC-04 | `TC04_DoDevet` | 08:00 – 09:00, 10, da | 10,00 | P4 |
| TC-05 | `TC05_Neclan` | 09:00 – 12:00, 10, ne | 30,00 | P5 |
| TC-06 | `TC06_SkratiPocetak` | 10:00 – 12:00, 10, ne | 20,00 | P6 |
| TC-07 | `TC07_SkratiKraj` | 09:00 – 11:00, 10, ne | 20,00 | P7 |
| TC-08 | `TC08_Clan` | 09:00 – 12:00, 10, da | 24,00 | P8 |
| TC-09 | `TC09_OdPodne` | 12:00 – 13:00, 10, da | 10,00 | P6 na crtežu, 15a → 15b → 17 u proširenom grafu |
| TC-10 | `TC10_NeclanPoslijePodne` | 13:00 – 14:00, 10, ne | 10,00 | P6 na crtežu, 15a → 17 u proširenom grafu |
| TC-11 | `TC11_ObjeGranice` | 09:30 – 10:30, 10, da | 8,00 | 11 → 12 → 13 → 14 → 15 → 16 |
| TC-12 | `TC12_DvaDana` | 11:30 – D+1 09:30, 10, da | 218,00 | 16 dvaput, po 30 min |
| TC-13 | `TC13_TriDana` | 08:00 – D+2 13:00, 10, da | 512,00 | 16 triput, po 3 h |
| TC-14 | `TC14_Zaokruzivanje` | 10:00 – 10:20, 5, da | 1,33 | 16 → 17 → 9 → 18 |
| TC-15 | `TC15_ObrnutiInterval` | 11:00 – 10:00, 10, da | `ArgumentException` za interval | P1 |
| TC-16 | `TC16_DioPrijeDevet` | 08:30 – 09:30, 10, da | 9,00 | 14 → 15 → 16 |
| TC-17 | `TC17_PoslijePodneDoSutra` | 13:00 – D+1 10:00, 10, da | 208,00 | 15 → 17 pa 15 → 16 |
| TC-18 | `TC18_DugInterval` | 00:00 – D+30 00:00, 10, da | 7020,00 | 16 trideset puta, po 3 h |

**Provjera višednevnog obračuna**

U TC-12 sesija traje 22 sata i obuhvata dva jutarnja intervala od po 30 minuta. Popust se obračunava na jedan sat, pa je cijena $22 \cdot 10 - 1 \cdot 10 \cdot 0{,}20 = 218$ KM.

### 2.3. Dokaz izvršavanja i pokrivenosti

**Screenshot Test Runner-a i Code Coverage alata**

Test Explorer prikazuje 18 uspješnih testova, bez neuspješnih ili preskočenih testova.

![Rezultat svih 18 white-box testova](dodatak_izvjestaju/Adnan_Abdukić/Testovi.png)

U ispisu za `IzracunajCijenu` šest linija ima po 2/2 pokrivena ishoda, a linija 34 sa složenim uslovom ima 4/4. Ukupno je pokriveno **16 od 16 evidentiranih ishoda grana (100 %)**. Nezavisan utjecaj uslova na odluku obrazložen je parovima testova u odjeljku 2.1.

![Ispis pokrivenosti grana po linijama analizirane metode](dodatak_izvjestaju/Adnan_Abdukić/Grane.webp)

[Prikaz pokrivenosti testne klase u Visual Studiju](dodatak_izvjestaju/Adnan_Abdukić/Pokrivenost.png) odnosi se na `IzracunajCijenuWhiteBoxTestovi`. Iz tog prikaza se ne može očitati procenat pokrivenosti linija same metode `IzracunajCijenu`.

---

## 3. Code Tuning (Optimizacija performansi)

**Alat korišten za mjerenje:** BenchmarkDotNet 0.15.8 uz `MemoryDiagnoser`, konfiguracija Release, .NET 9.0.23, Windows 11 i AMD Ryzen 5 7500F. Za svaku kombinaciju metode i ulaza korišteno je jedno pokretanje procesa, 5 iteracija zagrijavanja i 20 mjernih iteracija. Broj pojedinačnih poziva po iteraciji nije naveden u sažetku.

[Izvorni kod benchmarka](Aplikacija/Aplikacija.Benchmark/IzracunajCijenuBenchmarks.cs) · [Implementacije svih varijanti](Aplikacija/Aplikacija/Models/PricingService_Varijante.cs)

### 3.1. Pregled primijenjenih tehnika i rezultata mjerenja

Za poređenje koristim zajedničko [treće mjerenje](dodatak_izvjestaju/Adnan_Abdukić/Benchmark3.md) za aktivnog člana i 720 sati. Vrijeme je srednja vrijednost po pozivu iz kolone `Mean`, preračunata iz ns u µs dijeljenjem sa 1 000. Oznaka `–` u koloni `Allocated` prikazana je kao 0 B jer alat nije zabilježio alokacije po pozivu.

| Faza / Tehnika tuninga | Git Commit Hash | Opis izmjene (1 rečenica) | Vrijeme izvršavanja (µs) | Alocirana memorija (B) | McCabe ($V(G)$) | Indeks održavanja (MI) |
| :--- | :---: | :--- | ---: | ---: | :---: | :---: |
| **0. Baseline (prije tuninga)** | `b63acd4` | `IzracunajCijenu` čuva trajanja u listi i nakon petlje ih sabira pozivom `Sum()`. | 0,070459 | 608 | 9 | 52 |
| **1. Direktno sabiranje** | `fbed2f7` | `IzracunajCijenu1` dodaje svako trajanje direktno u zbir `snizeniTikovi`. | 0,021444 | 0 | 9 | 53 |
| **2. Izdvajanje provjere iz petlje** | `cf27455` | `IzracunajCijenu2` za nečlana vraća punu cijenu prije petlje i tako izbjegava provjeru članstva za svaki dan. | 0,020827 | 0 | 9 | 52 |
| **3. Direktni obračun** | `c57a154` | `IzracunajCijenu3` oduzima ukupno jutarnje trajanje do početka sesije od ukupnog jutarnjeg trajanja do kraja sesije. | 0,004813 | 0 | 5 | 54 |

**Mjerenja nakon pojedinačnih izmjena**

Svaki red predstavlja zasebno mjerenje za isti scenarij. U koloni alokacija vrijednosti prate redoslijed verzija slijeva nadesno.

| Izvještaj | Proširena (ns) | Verzija 1 (ns) | Verzija 2 (ns) | Verzija 3 (ns) | Alokacije po pozivu | Code Metrics |
| :--- | ---: | ---: | ---: | ---: | :--- | :--- |
| [Tuning 1](dodatak_izvjestaju/Adnan_Abdukić/Benchmark1.md) | 68,886 | 21,385 | – | – | 608 B / 0 B | [Faza 1](dodatak_izvjestaju/Adnan_Abdukić/Metrike1.png) |
| [Tuning 2](dodatak_izvjestaju/Adnan_Abdukić/Benchmark2.md) | 68,448 | 21,573 | 20,330 | – | 608 B / 0 B / 0 B | [Faza 2](dodatak_izvjestaju/Adnan_Abdukić/Metrike2.png) |
| [Tuning 3](dodatak_izvjestaju/Adnan_Abdukić/Benchmark3.md) | 70,459 | 21,444 | 20,827 | 4,813 | 608 B / 0 B / 0 B / 0 B | [Faza 3](dodatak_izvjestaju/Adnan_Abdukić/Metrike3.png) |

**[Regresijski testovi](Aplikacija/Aplikacija.Tests/Services/IzracunajCijenuRegresijaTestovi.cs)**

Nakon prvog tuninga prošla su oba testa, `IstiIznosiZaRazliciteIntervale` i `IstiIzuzeciIPoruke`. [Snimak rezultata](dodatak_izvjestaju/Adnan_Abdukić/regresija1.png) dodan je u commitu `1c04993`.

### 3.2. Diskusija (Performanse vs. Kvalitet koda)

**Git commit hash sa implementiranim promjenama:** `c57a154`

**Kratka analiza (maksimalno 4 rečenice)**

Za člana i 720 sati uklanjanje liste smanjilo je alokacije sa 608 B na 0 B i vrijeme sa 70,459 na 21,444 ns, uz isti $V(G)=9$ i porast MI sa 52 na 53. Izdvajanje provjere članstva najviše koristi nečlanu kod 720 sati (16,130 → 2,284 ns), a prebacivanje odluke ispred petlje zadržalo je $V(G)=9$ uz pad MI na 52. Direktni obračun uklanja petlju i tri odluke u njoj, pa $V(G)$ pada na 5, MI raste na 54, a vrijeme za člana i 720 sati pada na 4,813 ns, što je 93,17 % manje od početnog vremena. Za člana i 3 sata najbrža je prva verzija (3,211 ns), dok direktna formula za taj interval traje 5,178 ns.

---

## 4. Refaktoring

**Finalni Git commit hash (nakon refaktoringa):** `5e03da1`

### 4.1. Pregled refaktoring koraka po checklisti

| Redni br. | Naziv refaktoring tehnike | Stavka iz checkliste (Predavanje 8-1) | Kratki opis promjene u kodu |
| :---: | :--- | :--- | :--- |
| **1.** | Extract Method | Routine Level – Extract a routine | U `ProvjeriUlaz` izdvojio sam dvije provjere koje su povećavale kompleksnost glavne metode. |
| **2.** | Extract Method | Routine Level – Extract a routine | `JutarnjiTikoviDo` zamjenjuje dva ponovljena izraza za pune dane i dio tekućeg jutra, čime se skraćuje glavna metoda. |
| **3.** | Replace Magic Number | Data Level – Replace a magic number with a named constant | Konstante `PocetakPopusta`, `TrajanjePopusta` i `StopaPopusta` daju značenje vrijednostima 9 h, 3 h i 0,20 bez dodatnih odluka. |
| **4.** | Introduce Intermediate Variable | Data Level – Introduce an intermediate variable | `naplativiSati` odvaja primjenu popusta od množenja satnicom, bez promjene broja grana. |

### 4.2. Poređenje metrika (Poslije tuninga vs. Poslije refaktoringa)

Poređenje se odnosi na metode `IzracunajCijenu3` i `IzracunajCijenu4`. Promjene su izmjerene za sve korake refaktoringa zajedno.

| Metrika (Code Metrics) | Poslije Code Tuninga (Faza 3) | Poslije Refaktoringa (Faza 4) | Promjena ($\Delta$) |
| :--- | :---: | :---: | :---: |
| **Ciklomatska kompleksnost ($V(G)$)** | 5 | 3 | −2 |
| **Broj linija koda (LOC)** | 25 | 18 | −7 |
| **Indeks održavanja (MI)** | 54 | 60 | +6 |

**Screenshot finalnog stanja Code Metrics alata**

![IzracunajCijenu4, pomoćne metode i prethodne verzije](dodatak_izvjestaju/Adnan_Abdukić/Metrike4.png)

### 4.3. Zaključak o refaktoringu

**Kratka analiza (maksimalno 3 rečenice)**

Izdvajanjem provjera u `ProvjeriUlaz` kompleksnost glavne metode pala je sa 5 na 3, dok su obje provjere ostale u pomoćnoj metodi čiji je $V(G)=3$. Izdvajanje ponovljenog izraza u `JutarnjiTikoviDo` omogućilo je da se trajanje popusta pročita kao razlika dvije vrijednosti, a glavna metoda nakon svih izmjena ima 18 umjesto 25 linija. Imenovane konstante i varijabla `naplativiSati` olakšavaju praćenje obračuna, uz rast MI glavne metode sa 54 na 60.
