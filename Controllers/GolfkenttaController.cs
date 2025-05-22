using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using GolfProjekti.Models;
using GolfProjekti.ViewModel;

namespace GolfProjekti.Controllers
{
    public class GolfkenttaController : Controller
    {
        private GolfTulosEntities db = new GolfTulosEntities();

        // GET: Golfkentta
        public ActionResult Index(int? golfkenttaId, string golfkenttaNimi)
        {
            // Haetaan kaikki golfkentät tietokannasta
            var golfkentat = db.Golfkentta.AsQueryable();

            // Jos golfkenttaId on annettu, suodatetaan kentät sen perusteella
            if (golfkenttaId.HasValue)
            {
                golfkentat = golfkentat.Where(k => k.GolfkenttaID == golfkenttaId.Value);
            }
            // Jos golfkenttaNimi on annettu, suodatetaan kentät sen perusteella (nimihaku)
            if (!string.IsNullOrEmpty(golfkenttaNimi)) // Lisätty hakuehto golfkentän nimelle
            {
                golfkentat = golfkentat.Where(k => k.Nimi.ToLower().StartsWith(golfkenttaNimi.ToLower()));
            }
            // Muunnetaan hakutulokset ViewModel-muotoon, joka sisältää golfkentän tiedot ja keskiarvon arvosteluista
            var viewModel = golfkentat.Select(kentta => new GolfProjekti.ViewModel.GolfkenttaArvosteluViewModel
            {
                Golfkentta = kentta,
                Keskiarvo = db.Arvostelu
                    .Where(a => a.GolfkenttaID == kentta.GolfkenttaID)
                    .Select(a => (double?)a.Arvosana)
                    .Average()
            }).ToList();

            // Haetaan kolme parhaiten arvosteltua golfkenttää
            var topArvostelut = db.Arvostelu
                   .GroupBy(a => a.GolfkenttaID)  // Ryhmitellään arvostelut golfkentän ID:n mukaan
                   .Select(g => new TopArvosteluViewModel // Luodaan ViewModel kustakin ryhmästä
                   {
                       Golfkentta = g.FirstOrDefault().Golfkentta, // Otetaan golfkentän tiedot ensimmäisestä arvostelusta
                       Keskiarvo = g.Average(a => a.Arvosana),    // Lasketaan keskimääräinen arvosana
                       Arvosteluja = g.Count()                   // Lasketaan arvostelujen määrä
                   })
                   .OrderByDescending(g => g.Keskiarvo)          // Järjestetään laskevan keskiarvon mukaan
                   .ThenByDescending(g => g.Arvosteluja)        // Jos keskiarvot ovat samat, järjestetään arvostelujen määrän mukaan
                   .Take(3)                                      // Otetaan kolme parasta
                   .ToList();

            // Lähetetään golfkentätSelectListille pudotusvalikkoa varten
            ViewBag.Golfkentat = new SelectList(db.Golfkentta.ToList(), "GolfkenttaID", "Nimi");
            ViewBag.GolfkenttaNimi = golfkenttaNimi;
            ViewBag.TopArvostelut = topArvostelut;

            // Tarkistetaan onko käyttäjä kirjautunut ja asetetaan ViewBag.LoggedStatus sen mukaan
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else ViewBag.LoggedStatus = "In";

            return View(viewModel);
        }

        // GET: /Golfkentta/Arvostele/id
        // Näyttää näkymän golfkentän arvostelua varten.
        public ActionResult Arvostele(int? id)
        {
            // Tarkistetaan onko käyttäjä kirjautunut, muuten ohjataan kirjautumissivulle.
            if (Session["PelaajaID"] == null)
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Arvostele", "Golfkentta") });

            // Lähetetään GolfkenttaID ViewBag:iin pudotusvalikkoa varten
            ViewBag.GolfkenttaID = new SelectList(db.Golfkentta, "GolfkenttaID", "Nimi", id);

            return View();
        }

        // POST: /Golfkentta/Arvostele
        // Ottaa vastaan lähetetyn arvostelun ja tallentaa sen tietokantaan.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Arvostele([Bind(Include = "ArvosteluID,PelaajaID,GolfkenttaID,Arvosana,Kommentti,Arvostelupaivamaara")] Arvostelu arvostelu)
        {
            if (Session["PelaajaID"] == null)
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Arvostele", "Golfkentta") });

            // Asetetaan arvostelulle pelaajan ID sessiosta
            arvostelu.PelaajaID = (int)Session["PelaajaID"];
            arvostelu.Arvostelupaivamaara = DateTime.Now;
            // Jos malli on validi, tallennetaan arvostelu tietokantaan
            if (ModelState.IsValid)
            {
                db.Arvostelu.Add(arvostelu);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            // Lähetetään GolfkenttaID ViewBag:iin pudotusvalikkoa varten
            ViewBag.GolfkenttaID = new SelectList(db.Golfkentta, "GolfkenttaID", "Nimi", arvostelu.GolfkenttaID);

            // Tarkistetaan onko käyttäjä kirjautunut ja asetetaan ViewBag.LoggedStatus sen mukaan
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out"; ;

            }
            else ViewBag.LoggedStatus = "In";

            // Palautetaan näkymä arvostelumallin kanssa
            return View(arvostelu);
        }

        // GET: Golfkentta/Arvostelut/5
        // Näyttää golfkentän kaikki arvostelut
        public ActionResult Arvostelut(int? id)
        {
            // Tarkistetaan onko id null, jos on palautetaan BadRequest
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // Haetaan golfkenttä ja sen arvostelut ID:n perusteella
            var golfkentta = db.Golfkentta
                .Include("Arvostelu") // Huom: varmistetaan, että suhteet on määritelty
                .SingleOrDefault(g => g.GolfkenttaID == id);

            // Jos golfkenttää ei löydy, palautetaan HttpNotFound
            if (golfkentta == null)
            {
                return HttpNotFound();
            }

            // Haetaan arvostelut tälle kentälle
            var arvostelut = db.Arvostelu.Where(a => a.GolfkenttaID == id).ToList();

            // Lasketaan keskiarvo, jos arvosteluita on
            double keskiarvo = arvostelut.Any() ? arvostelut.Average(a => a.Arvosana) : 0;

            ViewBag.Keskiarvo = keskiarvo;
            ViewBag.Arvostelut = arvostelut;

            // Tarkistetaan onko käyttäjä kirjautunut
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out"; ;

            }
            else ViewBag.LoggedStatus = "In";

            return View(golfkentta);
        }

        // GET: /Golfkentta/Info/id
        // Näyttää golfkentän tiedot ja reiät.
        public ActionResult Info(int? id)
        {
            // Tarkistetaan onko id null, jos on palautetaan BadRequest
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            // Haetaan golfkentän tiedot ID:n perusteella
            var kentta = db.Golfkentta
                .Include("Reika") // Ladataan myös reiät
                .SingleOrDefault(i => i.GolfkenttaID == id);

            // Haetaan reiät erikseen
            var reika = db.Reika.Where(r => r.GolfkenttaID == id).ToList();

            // Lasketaan kentän yhteispar
            int yhteispar = kentta.Reika.Sum(kt => kt.Par);

            ViewBag.reika = reika;
            ViewBag.yhteispar = yhteispar;

            // Tarkistetaan onko käyttäjä kirjautunut
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out"; ;

            }
            else ViewBag.LoggedStatus = "In";

            // Palautetaan näkymä kentän tiedoilla
            return View(kentta);
        }

        // GET: Golfkentta/Create
        // Näyttää näkymän uuden golfkentän luomiseen
        public ActionResult Create()
        {
            // Tarkistetaan onko käyttäjä kirjautunut
            if (Session["PelaajaID"] == null)
            {
                // Jos ei ole kirjautunut, ohjataan Login-sivulle.
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Create", "Golfkentta") });
            }
            // Esitäytetään 18 reikää
            var model = new GolfkenttaCreateViewModel();
            for (int i = 1; i <= 18; i++)
            {
                model.Reiät.Add(new ReikaViewModel { ReikaNumero = i });
            }
            return View(model);
        }

        // POST: Golfkentta/Create
        // Luo uuden golfkentän tietokantaan
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(GolfkenttaCreateViewModel model)
        {         
            if (Session["PelaajaID"] == null)
            {             
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Create", "Golfkentta") });
            }
            // Tarkistetaan onko malli validi
            if (ModelState.IsValid)
            {
                // Luodaan uusi Golfkentta-objekti ja täytetään sen tiedot
                var golfkentta = new Golfkentta
                {
                    Nimi = model.Nimi,
                    Sijainti = model.Sijainti,
                    Kuvaus = model.Kuvaus,
                    GoogleMapsUrl = model.GoogleMapsUrl,
                    LisaysPvm = DateTime.Now,
                    Reika = model.Reiät.Select(r => new Reika // Mapataan ReikaViewModel-objektit Reika-objekteiksi
                    {
                        ReikaNumero = r.ReikaNumero,
                        Par = r.Par,
                        Pituus = r.Pituus
                    }).ToList()
                };
                // Lisätään uusi golfkenttä tietokantaan ja tallennetaan muutokset
                db.Golfkentta.Add(golfkentta);
                db.SaveChanges();

                return RedirectToAction("Index"); // tai esim. Details(golfkentta.GolfkenttaID)
            }
            // Jos malli ei ole validi, palautetaan lomake uudelleen virheviesteineen
            return View(model);
        }
    }
}
