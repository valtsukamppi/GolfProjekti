using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using GolfProjekti.Models;
using GolfProjekti.ViewModel;

namespace GolfProjekti.Controllers
{
    public class KilpailuController : Controller
    {
        private GolfTulosEntities db = new GolfTulosEntities();

        // GET: Kilpailu
        public ActionResult Index(string tila, int? golfkenttaId, int? pelimuotoId, string sortOrder = "asc", int sivu = 1)
        {
            // Määritellään kilpailujen määrä per sivu.
            int kilpailujaPerSivu = 10;

            // Haetaan nykyinen päivämäärä ja aika.
            var nyt = DateTime.Now;

            // Aloitetaan kilpailujen haku tietokannasta.
            var kilpailutQuery = db.Kilpailu
                .Include(k => k.Golfkentta)    
                .Include(k => k.Pelimuoto)    
                .AsQueryable(); // Muunnetaan IQueryable-muotoon, jotta voidaan lisätä suodattimia.

            // Suodatetaan kilpailut tilan perusteella ("meneillaan" tai "tulevat").
            if (tila == "meneillaan")
            {
                kilpailutQuery = kilpailutQuery.Where(k => k.Alkupaivamaara <= nyt && k.Loppupaivamaara >= nyt);
            }
            else if (tila == "tulevat")
            {
                kilpailutQuery = kilpailutQuery.Where(k => k.Alkupaivamaara > nyt);
            }

            // Suodatetaan kilpailut golfkentän perusteella, jos golfkenttaId on annettu.
            if (golfkenttaId.HasValue)
            {
                kilpailutQuery = kilpailutQuery.Where(k => k.GolfkenttaID == golfkenttaId.Value);
            }

            // Suodatetaan kilpailut pelimuodon perusteella, jos pelimuotoId on annettu.
            if (pelimuotoId.HasValue)
            {
                kilpailutQuery = kilpailutQuery.Where(k => k.PelimuotoID == pelimuotoId.Value);
            }

            // Lasketaan suodatettujen kilpailujen kokonaismäärä.
            var kilpailutYhteensa = kilpailutQuery.Count();

            kilpailutQuery = (sortOrder == "desc")
                ? kilpailutQuery.OrderByDescending(k => k.Alkupaivamaara)
                : kilpailutQuery.OrderBy(k => k.Alkupaivamaara);

            // Haetaan kilpailut sivutettuna ja järjestettynä alkamispäivän mukaan.
            var kilpailut = kilpailutQuery           
            .Skip((sivu - 1) * kilpailujaPerSivu)
            .Take(kilpailujaPerSivu)
            .ToList();

            // Asetetaan ViewBag-muuttujat näkymää varten.
            ViewBag.NykyinenSivu = sivu;
            ViewBag.SivujaYhteensa = (int)Math.Ceiling((double)kilpailutYhteensa / kilpailujaPerSivu); // Lasketaan sivujen kokonaismäärä.

            // Haetaan golfkentät ja pelimuodot pudotusvalikkoja varten.
            ViewBag.Golfkentat = new SelectList(db.Golfkentta.ToList(), "GolfkenttaID", "Nimi", golfkenttaId);
            ViewBag.ValittuGolfkenttaId = golfkenttaId;      // Asetetaan valittu golfkenttä, jotta se säilyy näkymässä.
            ViewBag.Pelimuodot = new SelectList(db.Pelimuoto.ToList(), "PelimuotoID", "Nimi", pelimuotoId);
            ViewBag.ValittuPelimuotoId = pelimuotoId;      // Asetetaan valittu pelimuoto, jotta se säilyy näkymässä.
            ViewBag.SortOrder = sortOrder;
            ViewBag.CurrentTila = tila;

            // Jos pelaaja on kirjautunut sisään, haetaan hänen liittymänsä kilpailut.
            if (Session["PelaajaID"] != null)
            {
                int pelaajaId = (int)Session["PelaajaID"];
                // Haetaan kilpailut, joihin pelaaja on liittynyt yksilökilpailuissa.
                var liitetytKilpailuIDt = db.KilpailunOsallistuja
                  .Where(ko => ko.PelaajaID == pelaajaId)
                  .Select(ko => ko.KilpailuID)
                  .ToList();

                // Haetaan kilpailut, joihin pelaaja on liittynyt joukkuekilpailuissa.
                var joukkueKilpailuIDt = db.JoukkueenPelaaja
                      .Where(jp => jp.PelaajaID == pelaajaId)
                      .Select(jp => jp.Joukkue.KilpailuID)
                      .Distinct()                      // Varmistetaan, että kilpailu ei ole mukana useammin kuin kerran.
                      .ToList();

                // Yhdistetään yksilö- ja joukkuekilpailujen ID:t.
                var kaikkiOsallistumiset = liitetytKilpailuIDt.Union(joukkueKilpailuIDt).ToList();
                // Asetetaan liitytyt kilpailut ViewBag:iin
                ViewBag.LiitetytKilpailut = kaikkiOsallistumiset;
            }
            else
            {
                // Jos pelaaja ei ole kirjautunut, asetetaan liitytyt kilpailut tyhjäksi listaksi.
                ViewBag.LiitetytKilpailut = new List<int>();
            }
            // Asetetaan nykyinen aika ViewBag:iin
            ViewBag.Nyt = DateTime.Now;
            
            ViewBag.LoggedStatus = Session["Kayttajatunnus"] == null ? "Out" : "In";
          
            return View(kilpailut);
        }


        public ActionResult Create()
        {
            // Tarkistetaan onko pelaaja kirjautunut sisään. Session["PelaajaID"] sisältää pelaajan ID:n, jos hän on kirjautunut.
            if (Session["PelaajaID"] == null)
            {
                // Jos pelaaja ei ole kirjautunut, hänet ohjataan kirjautumissivulle.
                // returnUrl-parametri määrittää, että kirjautumisen jälkeen käyttäjä ohjataan takaisin tälle sivulle (Create).
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Create", "Kilpailu") });
            }
            // Jos pelaaja on kirjautunut, asetetaan ViewBag-muuttujiin tiedot golfkentistä ja pelimuodoista, jotka näytetään pudotusvalikoissa näkymässä.
            ViewBag.GolfkenttaID = new SelectList(db.Golfkentta, "GolfkenttaID", "Nimi"); 
            ViewBag.PelimuotoID = new SelectList(db.Pelimuoto, "PelimuotoID", "Nimi");  

            return View(); 
        }
       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "KilpailuID,Nimi,GolfkenttaID,PelimuotoID,Alkupaivamaara,Loppupaivamaara")] Kilpailu kilpailu)
        {
            // Tarkistetaan onko pelaaja kirjautunut sisään.
            if (Session["PelaajaID"] == null)
            {
                // Jos pelaaja ei ole kirjautunut, hänet ohjataan kirjautumissivulle.
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Create", "Kilpailu") });
            }
            // Tarkistetaan onko lomakkeen tiedot validit. ModelState.IsValid on true, jos kaikki validointisäännöt täyttyvät.
            if (ModelState.IsValid)
            {
                // Jos tiedot ovat validit, luodaan uusi kilpailu tietokantaan.
                db.Kilpailu.Add(kilpailu); // Lisätään kilpailu-olio tietokannan kontekstiin.
                db.SaveChanges();        // Tallennetaan muutokset tietokantaan.
                return RedirectToAction("Index"); // Ohjataan käyttäjä Index-sivulle, jossa näytetään kilpailulistaus.
            }

            // Jos lomakkeen tiedot eivät ole validit, palautetaan Create-näkymä uudelleen virheviestien kera.
            // ViewBag-muuttujat asetetaan uudelleen, jotta pudotusvalikot toimivat oikein.
            ViewBag.GolfkenttaID = new SelectList(db.Golfkentta, "GolfkenttaID", "Nimi", kilpailu.GolfkenttaID);
            ViewBag.PelimuotoID = new SelectList(db.Pelimuoto, "PelimuotoID", "Nimi", kilpailu.PelimuotoID);

            return View(kilpailu); 
        }

        public ActionResult LiityKilpailuun(int kilpailuId)
        {
            // Tarkistetaan, onko pelaaja kirjautunut sisään.
            if (Session["PelaajaID"] == null)
            {              
                return RedirectToAction("Login", "Home");
            }
            // Haetaan kilpailun tiedot tietokannasta kilpailuId:n perusteella, sisältäen pelimuodon tiedot.
            var kilpailu = db.Kilpailu.Include("Pelimuoto").FirstOrDefault(k => k.KilpailuID == kilpailuId);

            // Tarkistetaan, onko kilpailun ilmoittautumisaika päättynyt.
            if (kilpailu.Loppupaivamaara < DateTime.Now)
            {
                // Jos kilpailu on jo päättynyt, asetetaan virheviesti TempDataan ja ohjataan käyttäjä Index-sivulle.
                TempData["Message"] = "Kilpailuun ei voi enää liittyä, koska se on jo päättynyt.";
                return RedirectToAction("Index");
            }
            // Haetaan pelaajan ID Session-muuttujasta.
            int pelaajaId = (int)Session["PelaajaID"];

            // Tarkistetaan, onko pelaaja jo liittynyt kilpailuun.
            bool onJoLiittynyt = db.KilpailunOsallistuja
            .Any(ko => ko.KilpailuID == kilpailuId && ko.PelaajaID == pelaajaId);

            // Jos pelaaja on jo liittynyt kilpailuun, asetetaan viesti TempDataan ja ohjataan Index-sivulle.
            if (onJoLiittynyt)
            {
                TempData["Message"] = "Olet jo liittynyt tähän kilpailuun.";
                return RedirectToAction("Index");
            }

            // Tarkistetaan kilpailun pelimuoto.
            if (kilpailu.Pelimuoto.Nimi == "Scramble")
            {
                // Jos pelimuoto on Scramble, ohjataan käyttäjä joukkueen luomiseen.
                return RedirectToAction("LuoJoukkue", new { kilpailuId = kilpailuId });
            }

            if (kilpailu.Pelimuoto.Nimi == "MatchPlay")
            {
                // Jos pelimuoto on MatchPlay, ohjataan käyttäjä valitsemaan vastustaja.
                return RedirectToAction("ValitseVastustaja", new { kilpailuId });
            }

            // Jos pelimuoto ei ole Scramble eikä MatchPlay, luodaan uusi KilpailunOsallistuja-olio.
            var osallistuja = new KilpailunOsallistuja
            {
                KilpailuID = kilpailuId,
                PelaajaID = pelaajaId
            };
          
            db.KilpailunOsallistuja.Add(osallistuja);
            db.SaveChanges();

            // Asetetaan onnistumisviesti TempDataan ja ohjataan käyttäjä Index-sivulle.
            TempData["Message"] = "Liityit kilpailuun onnistuneesti.";
            return RedirectToAction("Index");
        }

        public ActionResult SyotaNormaaliTulos(int kilpailuId)
        {
            // Tarkistetaan, onko pelaaja kirjautunut sisään. 
            if (Session["PelaajaID"] == null)
            {            
                return RedirectToAction("Login", "Home");
            }


            int pelaajaId = (int)Session["PelaajaID"];

            // Tarkistetaan, onko pelaaja jo syöttänyt tulokset tähän kilpailuun.
            bool onkoJoSyotetty = db.NormaaliTulos.Any(t => t.KilpailuID == kilpailuId && t.PelaajaID == pelaajaId);
            if (onkoJoSyotetty)
            {
                TempData["Message"] = "Tähän kilpailuun on jo syötetty tulokset.";
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString()); // Ohjataan edelliselle sivulle, jos sellainen on.
                }
                else
                {
                    return RedirectToAction("Index", "Kilpailu"); // Muuten ohjataan kilpailujen listaukseen.
                }
            }


            // Haetaan lista kilpailuista, joihin pelaaja on jo syöttänyt tulokset.
            var syotetytKilpailut = db.NormaaliTulos
               .Where(t => t.PelaajaID == pelaajaId)
               .Select(t => t.KilpailuID)
               .ToList();

            ViewBag.SyotetytTulokset = syotetytKilpailut; // Lähetetään lista näkymälle.

            // Haetaan kilpailun tiedot tietokannasta kilpailuId:n perusteella, sisältäen golfkentän tiedot.
            var kilpailu = db.Kilpailu.Include("Golfkentta").FirstOrDefault(k => k.KilpailuID == kilpailuId);

            if (kilpailu == null)
                return HttpNotFound(); 

            // Tarkistetaan, onko kilpailun pelimuoto "Normaali".
            if (kilpailu.Pelimuoto == null || kilpailu.Pelimuoto.Nimi != "Normaali")
            {
                return RedirectToAction("Index", "Kilpailu"); // Jos pelimuoto ei ole "Normaali", ohjataan kilpailujen listaukseen.
            }

            // Tarkistetaan, onko kilpailu jo päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Haetaan golfkentän reiät tietokannasta.
            var reiät = db.Reika
                   .Where(r => r.GolfkenttaID == kilpailu.GolfkenttaID)
                   .OrderBy(r => r.ReikaNumero) 
                   .ToList();

            // Luodaan viewmodel tulosten syöttämistä varten.
            var malli = new SyotaNormaaliTulosViewModel
            {
                KilpailuID = kilpailuId,
                Reikatulokset = reiät.Select(r => new NormaaliTulosViewModel
                {
                    ReikaID = r.ReikaID,
                    ReikaNumero = r.ReikaNumero,
                    Par = r.Par,
                    Lyonnit = 0 // Alustetaan lyönnit nollaksi.
                }).ToList()
            };

            ViewBag.LoggedStatus = Session["Kayttajatunnus"] == null ? "Out" : "In"; 

            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString(); //tallennetaan url edellisestä sivusta
            }

            return View(malli); 
        }

        [HttpPost]
        [ValidateAntiForgeryToken] 
        public ActionResult SyotaNormaaliTulos(SyotaNormaaliTulosViewModel model)
        {

            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            int pelaajaId = (int)Session["PelaajaID"];

            var kilpailu = db.Kilpailu.Include("Pelimuoto").FirstOrDefault(k => k.KilpailuID == model.KilpailuID);

            if (kilpailu == null || kilpailu.Pelimuoto.Nimi != "Normaali")
            {
                return RedirectToAction("Index", "Kilpailu");
            }
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                return RedirectToAction("Index", "Kilpailu");
            }

            bool tulosOnJoSyotetty = db.NormaaliTulos
            .Any(t => t.KilpailuID == model.KilpailuID && t.PelaajaID == pelaajaId);

            if (tulosOnJoSyotetty)
            {
                TempData["Message"] = "Tähän kilpailuun on jo syötetty tulokset.";
                return RedirectToAction("Index", "Kilpailu");
            }

            // Tarkistetaan, onko mallin tiedot validit (esim. onko lyöntimäärä positiivinen luku).
            if (ModelState.IsValid)
            {               
                foreach (var tulos in model.Reikatulokset)
                {
                    var normaaliTulos = new NormaaliTulos
                    {
                        KilpailuID = model.KilpailuID,
                        PelaajaID = pelaajaId,
                        ReikaID = tulos.ReikaID,
                        Lyonnit = tulos.Lyonnit
                    };
                    db.NormaaliTulos.Add(normaaliTulos); 
                }

                db.SaveChanges(); 
                return RedirectToAction("Index", "Kilpailu"); 
            }

            
            return View(model);
        }

        public ActionResult NaytaNormaaliTulokset(int kilpailuId)
        {
            // Haetaan kilpailun tiedot tietokannasta, sisältäen golfkentän tiedot.
            var kilpailu = db.Kilpailu.Include("Golfkentta").FirstOrDefault(k => k.KilpailuID == kilpailuId);

            // Jos kilpailua ei löydy, palautetaan 404 -virhe.
            if (kilpailu == null)
                return HttpNotFound();

            // Tarkistetaan, onko kilpailun pelimuoto "Normaali".
            if (kilpailu.Pelimuoto == null || kilpailu.Pelimuoto.Nimi != "Normaali")
            {
                // Jos pelimuoto ei ole "Normaali", ohjataan käyttäjä kilpailujen listaukseen.
                return RedirectToAction("Index", "Kilpailu");
            }

            // Haetaan tulokset tietokannasta ja muotoillaan ne näkymän tarvitsemaan muotoon.
            var pelaajatJaTulokset = db.NormaaliTulos
            .Where(t => t.KilpailuID == kilpailuId) 
                .Include(t => t.Pelaaja) 
                .Include(t => t.Reika) 
                .ToList() 
                .GroupBy(t => t.Pelaaja) // Ryhmitellään tulokset pelaajan mukaan.
                .Select(g => new NaytaNormaaliTulosViewModel 
                {
                    // Muodostetaan pelaajan nimi etu- ja sukunimestä.
                    PelaajaNimi = g.Key.Etunimi + " " + g.Key.Sukunimi,
                    // Muotoillaan reiän tulokset.
                    Reikatulokset = g.Select(t => new NormaaliViewModel
                    {
                        ReikaNumero = t.Reika.ReikaNumero, 
                        Lyonnit = t.Lyonnit, 
                        Par = t.Reika.Par 
                    }).OrderBy(t => t.ReikaNumero).ToList(), 
                    Yhteislyonnit = g.Sum(t => t.Lyonnit) // Lasketaan pelaajan yhteenlasketut lyönnit.
                    })
                    .OrderBy(p => p.Yhteislyonnit) // Järjestetään pelaajat tulosten mukaan (pienin ensin).
                        .ToList(); 

            // Lähetetään kilpailun nimi näkymälle.
            ViewBag.KilpailuNimi = kilpailu.Nimi;

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa. 
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }

            // Palautetaan näkymä, jossa on muotoillut tulokset.
            return View(pelaajatJaTulokset);
        }

        public ActionResult LuoJoukkue(int kilpailuId)
        {
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            int pelaajaId = (int)Session["PelaajaID"];

            // Tarkista onko pelaajalla jo joukkue kyseisessä kilpailussa
            bool onJoJoukkue = db.JoukkueenPelaaja
                .Any(jp => jp.PelaajaID == pelaajaId && jp.Joukkue.KilpailuID == kilpailuId);

            if (onJoJoukkue)
            {
                TempData["Message"] = "Olet jo luonut tai liittynyt joukkueeseen tässä kilpailussa.";
                return RedirectToAction("Index");
            }

            ViewBag.KilpailuID = kilpailuId;

            // Näytetään vain muut pelaajat, ei itseään
            var pelaajat = db.Pelaaja
                .Where(p => p.PelaajaID != pelaajaId)
                .Select(p => new
                {
                    PelaajaID = p.PelaajaID,
                    KokoNimi = p.Etunimi + " " + p.Sukunimi
                }).ToList();

            ViewBag.Pelaajat = new MultiSelectList(pelaajat, "PelaajaID", "KokoNimi");
            return View();
        }


        // POST: Kilpailu/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LuoJoukkue(string Nimi, int kilpailuId, List<int> valitutPelaajat)
        {
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            int pelaajaId = (int)Session["PelaajaID"];

            // Tarkista uudelleen ettei luoda toista joukkuetta
            bool onJoJoukkue = db.JoukkueenPelaaja
                .Any(jp => jp.PelaajaID == pelaajaId && jp.Joukkue.KilpailuID == kilpailuId);

            if (onJoJoukkue)
            {
                TempData["Message"] = "Olet jo luonut tai liittynyt joukkueeseen tässä kilpailussa.";
                return RedirectToAction("Index");
            }

            // Tarkista että 1-3 muuta pelaajaa on valittu
            if (valitutPelaajat == null || valitutPelaajat.Count < 1 || valitutPelaajat.Count > 3)
            {
                ModelState.AddModelError("", "Valitse 1–3 muuta pelaajaa joukkuetta varten.");
            }

            if (ModelState.IsValid)
            {
                var joukkue = new Joukkue
                {
                    Nimi = Nimi,
                    KilpailuID = kilpailuId
                };

                db.Joukkue.Add(joukkue);
                db.SaveChanges();

                // Lisää kirjautunut pelaaja ensin
                db.JoukkueenPelaaja.Add(new JoukkueenPelaaja
                {
                    JoukkueID = joukkue.JoukkueID,
                    PelaajaID = pelaajaId
                });

                // Lisää valitut pelaajat
                foreach (var id in valitutPelaajat)
                {
                    db.JoukkueenPelaaja.Add(new JoukkueenPelaaja
                    {
                        JoukkueID = joukkue.JoukkueID,
                        PelaajaID = id
                    });
                }

                // Lisää KilpailunOsallistuja, jotta pelaaja merkitään osallistujaksi
                db.KilpailunOsallistuja.Add(new KilpailunOsallistuja
                {
                    KilpailuID = kilpailuId,
                    PelaajaID = pelaajaId
                });

                db.SaveChanges();
                TempData["Message"] = "Joukkue luotu ja liityit kilpailuun!";
                return RedirectToAction("Index");
            }

            // Jos virhe, ladataan pelaajat uudelleen
            var pelaajat = db.Pelaaja
                .Where(p => p.PelaajaID != pelaajaId)
                .Select(p => new
                {
                    PelaajaID = p.PelaajaID,
                    KokoNimi = p.Etunimi + " " + p.Sukunimi
                }).ToList();

            ViewBag.Pelaajat = new MultiSelectList(pelaajat, "PelaajaID", "KokoNimi", valitutPelaajat);
            ViewBag.KilpailuID = kilpailuId;
            return View();
        }
        public ActionResult SyotaScrambleTulos(int kilpailuId)
        {         
            if (Session["PelaajaID"] == null)
            {               
                return RedirectToAction("Login", "Home");
            }

            // Haetaan pelaajan ID sessionista.
            int pelaajaId = (int)Session["PelaajaID"];

            // Haetaan kilpailun tiedot tietokannasta, sisältäen golfkentän.
            var kilpailu = db.Kilpailu.Include("Golfkentta").FirstOrDefault(k => k.KilpailuID == kilpailuId);

            // Tarkistetaan, onko kilpailun pelimuoto Scramble.
            if (kilpailu.Pelimuoto == null || kilpailu.Pelimuoto.Nimi != "Scramble")
            {
                // Jos pelimuoto ei ole Scramble, ohjataan kilpailulistaukseen.
                return RedirectToAction("Index", "Kilpailu");
            }
            // Haetaan pelaajan joukkueen ID tietokannasta.
            var joukkueId = db.JoukkueenPelaaja
                .Where(jp => jp.PelaajaID == pelaajaId && jp.Joukkue.KilpailuID == kilpailuId)
                .Select(jp => jp.JoukkueID)
                .FirstOrDefault();

            // Tarkistetaan, onko pelaajalla joukkuetta tässä kilpailussa.
            if (joukkueId == 0)
            {
                TempData["Message"] = "Sinulla ei ole joukkuetta tässä kilpailussa.";
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    return RedirectToAction("Index", "Kilpailu");
                }
            }
            // Tarkistetaan, onko joukkueen tulos jo syötetty.
            bool onJoSyotetty = db.ScrambleTulos.Any(t => t.KilpailuID == kilpailuId && t.JoukkueID == joukkueId);

            if (onJoSyotetty)
            {
                TempData["Message"] = "Tähän kilpailuun on jo syötetty tulokset joukkueeltasi.";
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Tarkistetaan, onko kilpailu päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Haetaan kilpailun golfkentän reiät.
            var reiät = db.Reika
            .Where(r => r.GolfkenttaID == kilpailu.GolfkenttaID)
            .OrderBy(r => r.ReikaNumero)
            .ToList();

            // Luodaan viewmodel tulosten syöttämistä varten.
            var malli = new SyotaScrambleTulosViewModel
            {
                KilpailuID = kilpailuId,
                Reikatulokset = reiät.Select(r => new NormaaliScrambleViewModel
                {
                    ReikaID = r.ReikaID,
                    ReikaNumero = r.ReikaNumero,
                    Par = r.Par,
                    Lyonnit = 0 // Alustetaan lyönnit nollaksi.
                }).ToList()
            };
            // Lähetetään tieto kirjautumisesta näkymälle.
            ViewBag.LoggedStatus = Session["Kayttajatunnus"] == null ? "Out" : "In";

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa.
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }

            // Palautetaan näkymä, jossa on tulosten syöttölomake.
            return View(malli);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SyotaScrambleTulos(SyotaScrambleTulosViewModel model)
        {
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Haetaan pelaajan ID sessionista.
            int pelaajaId = (int)Session["PelaajaID"];

            // Haetaan kilpailun tiedot tietokannasta, sisältäen pelimuodon.
            var kilpailu = db.Kilpailu.Include("Pelimuoto").FirstOrDefault(k => k.KilpailuID == model.KilpailuID);

            // Tarkistetaan, onko kilpailua olemassa ja onko sen pelimuoto Scramble.
            if (kilpailu == null || kilpailu.Pelimuoto.Nimi != "Scramble")
            {
                // Jos kilpailua ei löydy tai pelimuoto ei ole Scramble, ohjataan kilpailulistaukseen.
                return RedirectToAction("Index", "Kilpailu");
            }

            // Tarkistetaan, onko kilpailu päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                return RedirectToAction("Index", "Kilpailu");
            }

            // Haetaan pelaajan joukkueen ID tietokannasta.
            var joukkueId = db.JoukkueenPelaaja
            .Where(jp => jp.PelaajaID == pelaajaId && jp.Joukkue.KilpailuID == model.KilpailuID)
            .Select(jp => jp.JoukkueID)
            .FirstOrDefault();

            // Tarkistetaan, onko pelaajalla joukkuetta tässä kilpailussa.
            if (joukkueId == 0)
            {
                TempData["Message"] = "Sinulla ei ole joukkuetta tässä kilpailussa.";
                return RedirectToAction("Index", "Kilpailu");
            }
            // Tarkistetaan, onko tulos jo syötetty tälle joukkueelle tässä kilpailussa.
            bool tulosOnJoSyotetty = db.ScrambleTulos
          .Any(t => t.KilpailuID == model.KilpailuID && t.JoukkueID == joukkueId);

            if (tulosOnJoSyotetty)
            {
                TempData["Message"] = "Tähän kilpailuun on jo syötetty tulokset.";
                return RedirectToAction("Index", "Kilpailu");
            }

            // Tarkistetaan, onko modelin tiedot validit.
            if (ModelState.IsValid)
            {
                // Käydään läpi jokainen reiän tulos modelissa.
                foreach (var tulos in model.Reikatulokset)
                {
                    // Luodaan uusi ScrambleTulos -objekti.
                    var scrambleTulos = new ScrambleTulos
                    {
                        KilpailuID = model.KilpailuID,
                        JoukkueID = joukkueId,
                        ReikaID = tulos.ReikaID,
                        Lyonnit = tulos.Lyonnit
                    };
                    // Lisätään tulos tietokantaan.
                    db.ScrambleTulos.Add(scrambleTulos);
                }

                // Tallennetaan muutokset tietokantaan.
                db.SaveChanges();               
                TempData["Message"] = "Tulokset tallennettu onnistuneesti!";             
                return RedirectToAction("Index", "Kilpailu");
            }

            
            return View(model);
        }

        public ActionResult NaytaScrambleTulokset(int kilpailuId)
        {
            // Haetaan kilpailun tiedot tietokannasta, sisältäen golfkentän.
            var kilpailu = db.Kilpailu.Include("Golfkentta").FirstOrDefault(k => k.KilpailuID == kilpailuId);

            // Jos kilpailua ei löydy, palautetaan 404 -virhe.
            if (kilpailu == null)
                return HttpNotFound();

            // Tarkistetaan, onko kilpailun pelimuoto Scramble.
            if (kilpailu.Pelimuoto == null || kilpailu.Pelimuoto.Nimi != "Scramble")
            {
                // Jos pelimuoto ei ole Scramble, ohjataan kilpailulistaukseen.
                return RedirectToAction("Index", "Kilpailu");
            }

            // Haetaan ja muotoillaan Scramble-tulokset näytettäväksi.
            var JoukkueTulokset = db.ScrambleTulos
            .Where(t => t.KilpailuID == kilpailuId) 
                .Include(t => t.Joukkue)             
                .Include(t => t.Reika)               
                .ToList()                          
                .GroupBy(t => t.Joukkue) // Ryhmitellään tulokset joukkueen mukaan.
                .Select(g => new NaytaScrambleTulosViewModel // Muotoillaan tulokset näkymän mallin mukaisiksi.
                {
                    JoukkueNimi = g.Key.Nimi,         
                    Reikatulokset = g.Select(t => new ScrambleViewModel 
                    {
                        ReikaNumero = t.Reika.ReikaNumero, 
                        Lyonnit = t.Lyonnit,           
                        Par = t.Reika.Par               
                    }).OrderBy(t => t.ReikaNumero).ToList(), // Järjestetään reiät numerojärjestykseen.
                    Yhteislyonnit = g.Sum(t => t.Lyonnit)    // Lasketaan joukkueen yhteislyönnit.
                })
                    .OrderBy(p => p.Yhteislyonnit)             // Järjestetään joukkueet yhteislyöntien mukaan (pienimmästä suurimpaan).
                        .ToList();     
            
            // Lähetetään kilpailun nimi näkymälle.
            ViewBag.KilpailuNimi = kilpailu.Nimi;

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa.
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }
          
            return View(JoukkueTulokset);
        }

        public ActionResult ValitseVastustaja(int kilpailuId)
        {
            // Haetaan pelaajan ID sessionista.
            int pelaajaId = (int)Session["PelaajaID"];

            // Haetaan kaikki pelaajat, jotka eivät ole sama kuin kirjautunut pelaaja.
            var pelaajat = db.Pelaaja
            .Where(p => p.PelaajaID != pelaajaId)
            .ToList();

            // Lähetetään kilpailun ID näkymälle, jotta se on saatavilla lomakkeessa.
            ViewBag.KilpailuID = kilpailuId;

            // Palautetaan näkymä, jossa näytetään valittavissa olevat pelaajat.
            return View(pelaajat);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ValitseVastustaja(int kilpailuId, int vastustajaId)
        {
            // Haetaan pelaajan ID sessionista.
            int pelaajaId = (int)Session["PelaajaID"];

            // Luodaan lista kilpailun osallistujista, johon lisätään sekä pelaaja että vastustaja.
            var osallistujat = new List<KilpailunOsallistuja>
              {
                     new KilpailunOsallistuja { KilpailuID = kilpailuId, PelaajaID = pelaajaId }, // Lisätään pelaaja itse.
                     new KilpailunOsallistuja { KilpailuID = kilpailuId, PelaajaID = vastustajaId } // Lisätään valittu vastustaja.
              };

            // Lisätään osallistujat tietokantaan.
            db.KilpailunOsallistuja.AddRange(osallistujat);
            // Tallennetaan muutokset tietokantaan.
            db.SaveChanges();

            
            TempData["Message"] = "Liityit kilpailuun ja valitsit vastustajan.";
           
            return RedirectToAction("Index");
        }

        public ActionResult SyotaMatchPlayTulos(int kilpailuId)
        {
            // Tarkistetaan, onko pelaaja kirjautunut sisään. Jos ei, ohjataan kirjautumissivulle.
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Haetaan kilpailun tiedot tietokannasta, sisältäen golfkentän tiedot.
            var kilpailu = db.Kilpailu.Include(k => k.Golfkentta).FirstOrDefault(k => k.KilpailuID == kilpailuId); 
            
            if (kilpailu == null) return HttpNotFound();

            // Haetaan kirjautuneen pelaajan ID sessionista.
            var pelaajaId = (int)Session["PelaajaID"];

            // Haetaan kilpailun osallistujien ID:t. Oletetaan, että Match Play -kilpailussa on vain kaksi pelaajaa.
            var osallistujat = db.KilpailunOsallistuja
            .Where(k => k.KilpailuID == kilpailuId)
            .Select(p => p.PelaajaID).ToList();

            // Jos osallistujia ei ole tasan kaksi, ohjataan kilpailulistaukseen.
            if (osallistujat.Count != 2) return RedirectToAction("Index");

            // Haetaan vastustajan ID.
            int vastustajaId = osallistujat.FirstOrDefault(p => p != pelaajaId);

            // Tarkistetaan, onko tulos jo syötetty tälle kilpailulle ja pelaajalle.
            bool onJoSyotetty = db.MatchPlayTulos.Any(t => t.KilpailuID == kilpailuId && t.Pelaaja1ID == pelaajaId);
            if (onJoSyotetty)
            {
                TempData["Message"] = "Tähän kilpailuun on jo syötetty tulokset.";
                // Jos edellinen sivu on tiedossa, palataan siihen.
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    // Muuten palataan kilpailulistaukseen.
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Tarkistetaan, onko kilpailu jo päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                // Jos edellinen sivu on tiedossa, palataan siihen.
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    // Muuten palataan kilpailulistaukseen.
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Haetaan kaikki reiät kyseiseltä golfkentältä, järjestettynä numerojärjestykseen.
            var reiät = db.Reika.Where(r => r.GolfkenttaID == kilpailu.GolfkenttaID).OrderBy(r => r.ReikaNumero).ToList();

            // Haetaan pelaajien tiedot.
            var pelaaja1 = db.Pelaaja.Find(pelaajaId);
            var pelaaja2 = db.Pelaaja.Find(vastustajaId);

            // Luodaan malli näkymälle, joka sisältää tarvittavat tiedot tulosten syöttämiseen.
            var model = new MatchPlayReikaTulosViewModel
            {
                KilpailuID = kilpailuId,
                Pelaaja1ID = pelaajaId,
                Pelaaja2ID = vastustajaId,
                Pelaaja1Nimi = pelaaja1.Etunimi + " " + pelaaja1.Sukunimi,
                Pelaaja2Nimi = pelaaja2.Etunimi + " " + pelaaja2.Sukunimi,
                ReikaTulokset = reiät.Select(r => new ReikaTulosRivi // Muodostetaan lista reiän tulosriveistä.
                {
                    ReikaID = r.ReikaID,
                    ReikaNumero = r.ReikaNumero,
                    VoittajaPelaajaID = null         // Alustetaan voittaja nulliksi.
                }).ToList()
            };

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa.
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }
         
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SyotaMatchPlayTulos(MatchPlayReikaTulosViewModel model)
        {
            // Tarkistetaan, onko pelaaja kirjautunut sisään.
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Haetaan kilpailun tiedot tietokannasta.
            var kilpailu = db.Kilpailu.Find(model.KilpailuID);
            if (kilpailu == null)
            {
                return HttpNotFound();
            }

            // Tarkistetaan, onko kilpailu jo päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Tarkistetaan, onko mallin tila validi (esim. onko kaikki vaaditut tiedot annettu).
            if (ModelState.IsValid)
            {
                // Käydään läpi jokainen reiän tulos.
                foreach (var rivi in model.ReikaTulokset)
                {
                    // Luodaan uusi MatchPlayTulos -objekti ja asetetaan sen ominaisuudet.
                    db.MatchPlayTulos.Add(new MatchPlayTulos
                    {
                        KilpailuID = model.KilpailuID,
                        ReikaID = rivi.ReikaID,
                        Pelaaja1ID = model.Pelaaja1ID,
                        Pelaaja2ID = model.Pelaaja2ID,
                        VoittajaPelaajaID = rivi.VoittajaPelaajaID == 0 ? null : rivi.VoittajaPelaajaID // Jos voittaja on 0, asetetaan null.
                    });
                }

                // Tallennetaan tehdyt muutokset tietokantaan.
                db.SaveChanges();              
                return RedirectToAction("Index", "Kilpailu");
            }
         
            return View(model);
        }

        public ActionResult NaytaMatchPlayTulokset(int kilpailuId)
        {
            // Haetaan kilpailun tiedot tietokannasta, sisältäen golfkentän tiedot.
            var kilpailu = db.Kilpailu
               .Include(k => k.Golfkentta)
               .FirstOrDefault(k => k.KilpailuID == kilpailuId);

            // Jos kilpailua ei löydy, palautetaan 404 -virhe.
            if (kilpailu == null) return HttpNotFound();

            // Haetaan Match Play -tulokset tietokannasta, sisältäen tarvittavat relaatiot.
            var tulokset = db.MatchPlayTulos
               .Where(t => t.KilpailuID == kilpailuId)
               .Include(t => t.Reika)
               .Include(t => t.Pelaaja1)
               .Include(t => t.Pelaaja2)
               .ToList();

            // Alustetaan muuttujat pelaajien nimille ja voitoille.
            string pelaaja1Nimi = "Tuntematon";
            string pelaaja2Nimi = "Tuntematon";
            int pelaaja1Voitot = 0;
            int pelaaja2Voitot = 0;
            List<MatchPlayReikaTulosNakyma> reikaTulokset = new List<MatchPlayReikaTulosNakyma>();

            // Jos tuloksia löytyy...
            if (tulokset.Any())
            {
                // Haetaan pelaajien tiedot ensimmäisestä tulosriviistä.
                var pelaaja1 = tulokset.First().Pelaaja1;
                var pelaaja2 = tulokset.First().Pelaaja2;

                // Asetetaan pelaajien nimet.
                pelaaja1Nimi = pelaaja1.Etunimi + " " + pelaaja1.Sukunimi;
                pelaaja2Nimi = pelaaja2.Etunimi + " " + pelaaja2.Sukunimi;

                // Muodostetaan lista reiän tuloksista näkymää varten.
                reikaTulokset = tulokset.OrderBy(t => t.Reika.ReikaNumero).Select(t =>
                {
                    string voittajaNimi;
                    // Määritetään reiän voittaja ja kasvatetaan pelaajan voittojen määrää.
                    if (t.VoittajaPelaajaID == pelaaja1.PelaajaID)
                    {
                        pelaaja1Voitot++;
                        voittajaNimi = pelaaja1.Etunimi + " " + pelaaja1.Sukunimi;
                    }
                    else if (t.VoittajaPelaajaID == pelaaja2.PelaajaID)
                    {
                        pelaaja2Voitot++;
                        voittajaNimi = pelaaja2.Etunimi + " " + pelaaja2.Sukunimi;
                    }
                    else
                    {
                        voittajaNimi = "Tasapeli";
                    }

                    // Luodaan uusi näkymämalli reiän tulokselle.
                    return new MatchPlayReikaTulosNakyma
                    {
                        ReikaNumero = t.Reika.ReikaNumero,
                        VoittajaNimi = voittajaNimi
                    };
                }).ToList();
            }

            // Luodaan lopullinen näkymämalli, joka sisältää kaikki tarvittavat tiedot tulosten näyttämiseen.
            var model = new NaytaMatchPlayTulosViewModel
            {
                Pelaaja1Nimi = pelaaja1Nimi,
                Pelaaja2Nimi = pelaaja2Nimi,
                Pelaaja1Voitot = pelaaja1Voitot,
                Pelaaja2Voitot = pelaaja2Voitot,
                ReikaTulokset = reikaTulokset
            };

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa.
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }

            // Palautetaan näkymä, joka näyttää Match Play -tulokset.
            return View(model);
        }


        public ActionResult SyotaPistebogeyTulos(int kilpailuId)
        {
            // Tarkistetaan, onko pelaaja kirjautunut sisään.
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Haetaan pelaajan ID sessionista.
            int pelaajaId = (int)Session["PelaajaID"];

            // Tarkistetaan, onko pelaaja jo syöttänyt tuloksen tähän kilpailuun.
            bool tulosOnJoSyotetty = db.PistebogeyReikaTulos
            .Any(t => t.KilpailuID == kilpailuId && t.PelaajaID == pelaajaId);

            if (tulosOnJoSyotetty)
            {
                TempData["Message"] = "Olet jo syöttänyt tuloksen tähän kilpailuun.";
                // Jos edellinen sivu on tiedossa, palataan siihen.
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {                 
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Haetaan kilpailun tiedot tietokannasta, sisältäen golfkentän tiedot.
            var kilpailu = db.Kilpailu.Include(k => k.Golfkentta).FirstOrDefault(k => k.KilpailuID == kilpailuId);
            
            if (kilpailu == null) return HttpNotFound();

            // Tarkistetaan, onko kilpailu jo päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                // Jos edellinen sivu on tiedossa, palataan siihen.
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {                 
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Haetaan kaikki reiät kyseiseltä golfkentältä, järjestettynä numerojärjestykseen.
            var reiät = db.Reika.Where(r => r.GolfkenttaID == kilpailu.GolfkenttaID).OrderBy(r => r.ReikaNumero).ToList();

            // Haetaan pelaajan tiedot.
            var pelaaja = db.Pelaaja.Find(pelaajaId);

            // Luodaan malli näkymälle, joka sisältää tarvittavat tiedot tulosten syöttämiseen.
            var model = new PistebogeySyottoViewModel
            {
                KilpailuID = kilpailuId,
                PelaajaID = pelaajaId,
                PelaajaNimi = pelaaja.Etunimi + " " + pelaaja.Sukunimi,
                ReikaTulokset = reiät.Select(r => new PistebogeyReikaTulosRivi
                {
                    ReikaID = r.ReikaID,
                    ReikaNumero = r.ReikaNumero,
                    Par = r.Par,
                    Pisteet = 0 // Alustetaan pisteet nollaksi.
                }).ToList()
            };

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa.
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }
           
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SyotaPistebogeyTulos(PistebogeySyottoViewModel model)
        {
            // Tarkistetaan, onko pelaaja kirjautunut sisään.
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Haetaan kilpailun tiedot tietokannasta.
            var kilpailu = db.Kilpailu.Find(model.KilpailuID);
            if (kilpailu == null)
            {
                return HttpNotFound();
            }

            // Tarkistetaan, onko kilpailu jo päättynyt.
            if (kilpailu.Loppupaivamaara <= DateTime.Now)
            {
                TempData["Message"] = "Kilpailu on päättynyt. Tuloksia ei voi enää syöttää.";
                // Jos edellinen sivu on tiedossa, palataan siihen.
                if (Request.UrlReferrer != null)
                {
                    return Redirect(Request.UrlReferrer.ToString());
                }
                else
                {                   
                    return RedirectToAction("Index", "Kilpailu");
                }
            }

            // Tarkistetaan, onko mallin tila validi (esim. onko kaikki vaaditut tiedot annettu).
            if (ModelState.IsValid)
            {
                // Käydään läpi jokainen reiän tulos.
                foreach (var rivi in model.ReikaTulokset)
                {
                    // Luodaan uusi PistebogeyReikaTulos -objekti ja asetetaan sen ominaisuudet.
                    db.PistebogeyReikaTulos.Add(new PistebogeyReikaTulos
                    {
                        KilpailuID = model.KilpailuID,
                        PelaajaID = model.PelaajaID,
                        ReikaID = rivi.ReikaID,
                        Pisteet = rivi.Pisteet // Tallennetaan reiän pisteet.
                    });
                }

                // Tallennetaan tehdyt muutokset tietokantaan.
                db.SaveChanges();
                
                return RedirectToAction("Index", "Kilpailu");
            }
          
            return View(model);
        }

        public ActionResult NaytaPistebogeyTulokset(int kilpailuId)
        {
            // Haetaan Pistebogey-tulokset tietokannasta, sisältäen tarvittavat relaatiot.
            var tulokset = db.PistebogeyReikaTulos
                .Include(t => t.Reika)            
                .Include(t => t.Kilpailu)        
                .Include(t => t.Kilpailu.Golfkentta) 
                .Include(t => t.Pelaaja)        
                .Where(t => t.KilpailuID == kilpailuId) // Suodatetaan tulokset kilpailun ID:n perusteella.
                                                        // Ryhmitellään tulokset kilpailun ja pelaajan mukaan, jotta saadaan kunkin pelaajan kokonaistulokset kilpailussa.
                .GroupBy(t => new { t.KilpailuID, t.PelaajaID })
                 // Muodostetaan kullekin ryhmälle NaytaPistebogeyTulosViewModel -objekti.
                .Select(g => new NaytaPistebogeyTulosViewModel
                {
                    KilpailuID = g.Key.KilpailuID,                      
                    PelaajaID = g.Key.PelaajaID,                      
                    GolfkenttaNimi = g.FirstOrDefault().Kilpailu.Golfkentta.Nimi,  
                    PelaajaNimi = g.FirstOrDefault().Pelaaja.Etunimi + " " + g.FirstOrDefault().Pelaaja.Sukunimi, 
                    PisteetYhteensa = g.Sum(x => x.Pisteet),                    // Lasketaan pelaajan kokonaispisteet.
                                                                                // Muodostetaan lista rei'ittäisistä tuloksista, järjestettynä reiän numeron mukaan.
                    Reiakohtaiset = g.OrderBy(x => x.Reika.ReikaNumero)
                      .Select(x => new ReikaPisteViewModel
                      {
                          ReikaNumero = x.Reika.ReikaNumero, // Asetetaan reiän numero.
                          Par = x.Reika.Par,                      // Asetetaan reiän par-luku.
                          Pisteet = x.Pisteet                    // Asetetaan reiän pisteet.
                      }).ToList()
                        })
                        .ToList();

            // Tallennetaan edellisen sivun URL, jotta voidaan palata sinne tarvittaessa.
            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }
           
            return View(tulokset);
        }

        public ActionResult OmatKilpailut(int? golfkenttaId, int? pelimuotoId, int sivu = 1)
        {
            // Määritellään kilpailujen määrä per sivu.
            int kilpailujaPerSivu = 10;

            // Tarkistetaan, onko pelaaja kirjautunut sisään.
            if (Session["PelaajaID"] == null)
                return RedirectToAction("Index", "Home");

            // Haetaan pelaajan ID sessionista.
            int pelaajaId = (int)Session["PelaajaID"];
            // Luodaan uusi lista OmaKilpailuViewModel -objekteja varten.
            var malli = new List<OmaKilpailuViewModel>();

            // --- Yksilökilpailut ---
            // Haetaan kaikki yksilökilpailut, joihin pelaaja on osallistunut.
            var yksilot = db.KilpailunOsallistuja
                .Include(k => k.Kilpailu.Pelimuoto)    
                .Include(k => k.Kilpailu.Golfkentta)  
                .Where(k => k.PelaajaID == pelaajaId)  
                .Where(k => (!golfkenttaId.HasValue || k.Kilpailu.GolfkenttaID == golfkenttaId)  // Suodatetaan golfkentän perusteella, jos annettu.
                         && (!pelimuotoId.HasValue || k.Kilpailu.PelimuotoID == pelimuotoId))  // Suodatetaan pelimuodon perusteella, jos annettu.
                .ToList();
            // Muunnetaan haetut tiedot OmaKilpailuViewModel -objekteiksi ja lisätään ne listaan.
            malli.AddRange(yksilot.Select(ko => new OmaKilpailuViewModel
            {
                KilpailuID = ko.KilpailuID,
                KilpailuNimi = ko.Kilpailu?.Nimi,                  // Käytetään null-conditional operattoria.
                Pelimuoto = ko.Kilpailu?.Pelimuoto?.Nimi,      // Käytetään null-conditional operattoria.
                Kentta = ko.Kilpailu?.Golfkentta?.Nimi,        // Käytetään null-conditional operattoria.
                Alkupaiva = ko.Kilpailu?.Alkupaivamaara ?? DateTime.MinValue, // Käytetään null-coalescing operattoria.
                Tyyppi = "Yksilö"
            }));

            // --- Joukkuekilpailut ---
            // Haetaan kaikki joukkuekilpailut, joissa pelaaja on mukana.
            var joukkueet = db.JoukkueenPelaaja
                 .Include(jp => jp.Joukkue.Kilpailu.Pelimuoto)  
                 .Include(jp => jp.Joukkue.Kilpailu.Golfkentta) 
                 .Where(jp => jp.PelaajaID == pelaajaId)    
                 .Where(jp => (!golfkenttaId.HasValue || jp.Joukkue.Kilpailu.GolfkenttaID == golfkenttaId)  // Suodatetaan golfkentän perusteella, jos annettu.
                          && (!pelimuotoId.HasValue || jp.Joukkue.Kilpailu.PelimuotoID == pelimuotoId))  // Suodatetaan pelimuodon perusteella, jos annettu.
                .ToList();

            // Käydään läpi jokainen joukkuekilpailu.
            foreach (var jp in joukkueet)
            {
                var kilpailu = jp.Joukkue?.Kilpailu;
                // Jos kilpailua ei löydy, jatketaan seuraavaan iteraatioon.
                if (kilpailu == null) continue;

                // Haetaan muut pelaajat samasta joukkueesta.
                var muutPelaajat = db.JoukkueenPelaaja
                      .Where(p => p.JoukkueID == jp.JoukkueID && p.PelaajaID != pelaajaId)
                      .Select(p => p.Pelaaja.Etunimi + " " + p.Pelaaja.Sukunimi) // Muodostetaan pelaajan nimi.
                      .ToList();

                // Lisätään joukkuekilpailun tiedot malliin.
                malli.Add(new OmaKilpailuViewModel
                {
                    KilpailuID = kilpailu.KilpailuID,
                    KilpailuNimi = kilpailu.Nimi,
                    Pelimuoto = kilpailu.Pelimuoto?.Nimi,
                    Kentta = kilpailu.Golfkentta?.Nimi,
                    Alkupaiva = kilpailu.Alkupaivamaara,
                    Tyyppi = "Joukkue",
                    JoukkueenPelaajat = muutPelaajat              // Lisätään joukkueen muut pelaajat.
                });
            }

            // --- Match Play -kilpailut ---
            // Haetaan kaikki Match Play -kilpailut, joissa pelaaja on mukana.
            var matchit = db.MatchPlayTulos
                .Include(m => m.Kilpailu.Pelimuoto)    
                .Include(m => m.Kilpailu.Golfkentta)  
                .Include(m => m.Pelaaja1)            
                .Include(m => m.Pelaaja2)            
                .Where(m => m.Pelaaja1ID == pelaajaId || m.Pelaaja2ID == pelaajaId) // Haetaan kilpailut, joissa pelaaja on Pelaaja1 tai Pelaaja2.
                .Where(m => (!golfkenttaId.HasValue || m.Kilpailu.GolfkenttaID == golfkenttaId)  // Suodatetaan golfkentän perusteella, jos annettu.
                         && (!pelimuotoId.HasValue || m.Kilpailu.PelimuotoID == pelimuotoId))  // Suodatetaan pelimuodon perusteella, jos annettu.
                .GroupBy(m => m.KilpailuID)                                                  // Ryhmitellään tulokset kilpailun ID:n mukaan, jotta vältetään duplikaatit.
                .Select(g => g.FirstOrDefault())                                        // Otetaan kustakin ryhmästä ensimmäinen (ja ainoa) tulos.
                .ToList();

            // Käydään läpi jokainen Match Play -kilpailu.
            foreach (var m in matchit)
            {
                var kilpailu = m.Kilpailu;
                // Jos kilpailua ei löydy, jatketaan seuraavaan iteraatioon.
                if (kilpailu == null) continue;

                string vastustaja = null;
                // Määritetään vastustajan nimi.
                if (m.Pelaaja1ID == pelaajaId && m.Pelaaja2ID != pelaajaId)
                {
                    var p2 = db.Pelaaja.Find(m.Pelaaja2ID);
                    if (p2 != null) vastustaja = p2.Etunimi + " " + p2.Sukunimi;
                }
                else if (m.Pelaaja2ID == pelaajaId && m.Pelaaja1ID != pelaajaId)
                {
                    var p1 = db.Pelaaja.Find(m.Pelaaja1ID);
                    if (p1 != null) vastustaja = p1.Etunimi + " " + p1.Sukunimi;
                }

                // Lisätään Match Play -kilpailun tiedot malliin.
                malli.Add(new OmaKilpailuViewModel
                {
                    KilpailuID = kilpailu.KilpailuID,
                    KilpailuNimi = kilpailu.Nimi,
                    Pelimuoto = kilpailu.Pelimuoto?.Nimi,
                    Kentta = kilpailu.Golfkentta?.Nimi,
                    Alkupaiva = kilpailu.Alkupaivamaara,
                    Tyyppi = "MatchPlay",
                    Vastustaja = vastustaja                    // Lisätään vastustajan nimi.
                });
            }
            // Lasketaan kaikkien kilpailujen määrä.
            int yhteensa = malli.Count;
            // Otetaan vain tietty määrä kilpailuja sivulla näytettäväksi.
            var paginatedMalli = malli
            .OrderByDescending(k => k.Alkupaiva)        // Järjestetään kilpailut alkamispäivän mukaan (uusimmat ensin).
                .Skip((sivu - 1) * kilpailujaPerSivu)        // Ohitetaan jo näytetyt kilpailut.
                .Take(kilpailujaPerSivu)                    // Otetaan haluttu määrä kilpailuja.
                .ToList();

            // Lasketaan sivujen kokonaismäärä.
            int sivujaYhteensa = (int)Math.Ceiling((double)yhteensa / kilpailujaPerSivu);
            malli = malli.Skip((sivu - 1) * kilpailujaPerSivu).Take(kilpailujaPerSivu).ToList();

            // Asetetaan ViewBag-muuttujat näkymää varten.
            ViewBag.NykyinenSivu = sivu;
            ViewBag.SivujaYhteensa = sivujaYhteensa;
            ViewBag.Golfkentat = new SelectList(db.Golfkentta.ToList(), "GolfkenttaID", "Nimi");      // Golfkentät pudotusvalikkoa varten.
            ViewBag.Pelimuodot = new SelectList(db.Pelimuoto.ToList(), "PelimuotoID", "Nimi");      // Pelimuodot pudotusvalikkoa varten.

            // Asetetaan valitut suodattimet ViewBag-muuttujiin, jotta ne säilyvät näkymässä.
            ViewBag.ValittuGolfkenttaId = golfkenttaId;
            ViewBag.ValittuPelimuotoId = pelimuotoId;

            // Haetaan pelaajan liittymät kilpailut
            ViewBag.liitetytKilpailut = db.KilpailunOsallistuja
            .Where(k => k.PelaajaID == pelaajaId)
            .Select(k => k.KilpailuID)
            .Distinct()
            .ToList();

            // Haetaan kilpailut, joihin pelaaja on syöttänyt tulokset
            var syotetytNormaalit = db.NormaaliTulos
            .Where(t => t.PelaajaID == pelaajaId)
            .Select(t => t.KilpailuID);

            var syotetytPistebogeyt = db.PistebogeyReikaTulos
              .Where(t => t.PelaajaID == pelaajaId)
              .Select(t => t.KilpailuID);

            var syotetytScramblet = db.ScrambleTulos
              .Where(t => t.Joukkue.JoukkueenPelaaja.Any(j => j.PelaajaID == pelaajaId))
              .Select(t => t.KilpailuID);

            var syotetytMatchPlayt = db.MatchPlayTulos
              .Where(t => t.Pelaaja1ID == pelaajaId || t.Pelaaja2ID == pelaajaId)
              .Select(t => t.KilpailuID);

            var syotetytKilpailut = syotetytNormaalit
              .Union(syotetytPistebogeyt)
              .Union(syotetytScramblet)
              .Union(syotetytMatchPlayt)
              .Distinct()
              .ToList();

            ViewBag.SyotetytTulokset = syotetytKilpailut;

            // Palautetaan näkymä, jossa on sivutetut kilpailut.
            return View(paginatedMalli);
        }




    }
}
