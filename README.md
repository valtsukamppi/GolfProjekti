# GolfProjekti

GolfScore on ASP.NET MVC -sovellus, jonka avulla käyttäjät voivat:

1.Tallentaa ja tarkastella golfkierroksia

2.Osallistua kilpailuihin eri pelimuodoilla (esim. pistebogey, scramble, match play, normaali)

3.Arvostella golfkenttiä

4.Luoda uusia kenttiä ja reikiä

5.Hallita omaa profiilia, mukaan lukien profiilikuvan lisäys

6.Tarkastella kilpailutuloksia pelaaja- ja joukkuetasolla

# Koostuu erillaisista sivuista 

Home, jossa näkyy uusia asioita, joita on lisätty sivulle. Uudet golfkentät ja golfkenttien uusimmat arvostelut ja parhaitenarvostellut. Etusivulla on myös meneillään olevat kilpailut ja tulevat kilpailut esillä. 

Kierros-sivun, joka näyttää kaikkien pelattujen kierrosten listan. Täsä on kaikkien pelaajinen kierrokset. Sisältää suodatuksen kentän, pelipäivän ja pelaajan mukaan. Mahdollissuus katsoa lisätietoja, jossa näkyy tulokset reijittäin. 

Pelaa.sivu, jossa valitaan golfkenttä, mitä halutaan pelata ja sitten tulee esille valitun golfkentän reijät johon voi sitten syöttää omat tulosket. 

Golfkenttä-sivu, jossa on listaus kaikista golfkentistä. Mahdollisuus lisätä uusi kenttä ja siihen kuuluvat reiät. Näyttää golfkenttien arvostelut ja keskiarvot, sekä käyttäjä voi antaa oman arvostelun kentästä.

Kilpailu-sivu. Näyttää kaikki järjestetyt kilpailut. Rekisteröitynyt pelaaja voi luoda uuden kilpailun ja valita pelimuodon. Pelaaja voi liittyä kilpailuun (tai tiimiin, jos kyseessä on joukkuekilpailu).

Profiili-sivu, jossa näyttää pelaajan oman profiilin tiedot ja mahdollisuus muokata omia tietoja. Profiili sivulta näkee omat pelatut kierrokset ja kilpailut johon on liittynyt. 

GolfScore sivulla on kirjautuminen, rekisteröityminen ja uloskirjautuminen mahdollista. Sivu näyttää oletko kirjatunut sisään. 

# Toiminnot 

Tietokanta	Entity Framework, Code First

Mallit	Pelaaja, Kierros, KierrosTulos, Golfkentta, Reika, Arvostelu, Kilpailu, NormaaliTulos, MatchPlayTulos, PistebogeyTulos, ScrambleTulos, Joukkue, MatchPlayJoukkue, KierrosOsallistujat 

Autentikointi	Session-pohjainen tarkistus (Session["Kayttajatunnus"])

Layout	Razor-näkymät, Bootstrap
