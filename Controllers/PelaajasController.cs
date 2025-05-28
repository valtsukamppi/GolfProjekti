using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using GolfProjekti.Models;
using GolfProjekti.ViewModel;

namespace GolfProjekti.Controllers
{
    public class PelaajasController : Controller
    {
        private GolfTulosEntities db = new GolfTulosEntities();

        // GET: Pelaajas
        public ActionResult Index()
        {
            // Tarkistetaan, onko käyttäjä kirjautunut sisään.
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home"); // Ohjataan kirjautumissivulle, jos ei ole sisäänkirjautunut
            }

            // Haetaan kirjautuneen pelaajan ID Session-muuttujasta.
            int pelaajaID = (int)Session["PelaajaID"];

            using (GolfTulosEntities db = new GolfTulosEntities())
            {
                // Haetaan pelaajan tiedot tietokannasta ID:n perusteella.
                Pelaaja pelaaja = db.Pelaaja.Find(pelaajaID);
                // Jos pelaajaa ei löydy, palautetaan "Ei löydy" -virhe.
                if (pelaaja == null)
                {
                    return HttpNotFound();
                }
                ViewBag.LoggedStatus = "In";
                // Palautetaan näkymä pelaajan tiedoilla.
                return View(pelaaja);
            }
        }

        public ActionResult Edit(int? id)
        {
            // Tarkistetaan, onko ID:tä annettu.
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            // Haetaan kirjautuneen pelaajan ID Session-muuttujasta.
            int pelaajaID = (int)Session["PelaajaID"];

            // Haetaan pelaajan tiedot tietokannasta ID:n perusteella.
            Pelaaja pelaaja = db.Pelaaja.Find(pelaajaID);
            // Jos pelaajaa ei löydy, palautetaan "Ei löydy" -virhe.
            if (pelaaja == null)
            {
                return HttpNotFound();
            }
            ViewBag.LoggedStatus = "In";
            // Palautetaan näkymä pelaajan tietojen muokkaamista varten.
            return View(pelaaja);
        }

        // POST: Pelaajas/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "PelaajaID,Etunimi,Sukunimi,Syntymaaika,Tasoitus,Sahkoposti,Puhelin,Osoite,Postinumero,Kaupunki,Maa,Jasenkentta,Kuva")] Pelaaja pelaaja, HttpPostedFileBase KuvaTiedosto)
        {
            // Tarkistetaan, onko malli validi.
            if (ModelState.IsValid)
            {
                // Tarkistetaan, onko kuvatiedosto lähetetty ja onko sen koko suurempi kuin 0.
                if (KuvaTiedosto != null && KuvaTiedosto.ContentLength > 0)
                {
                    // Tallenna kuva palvelimelle
                    var tiedostonimi = Path.GetFileName(KuvaTiedosto.FileName);
                    var polku = Path.Combine(Server.MapPath("~/Images/Pelaajat"), tiedostonimi);
                    KuvaTiedosto.SaveAs(polku);

                    // Aseta tiedostonimi tietokantaan
                    pelaaja.Kuva = "/Images/Pelaajat/" + tiedostonimi;
                }

                // Merkitään entiteetti muokatuksi ja tallennetaan muutokset tietokantaan.
                db.Entry(pelaaja).State = (System.Data.Entity.EntityState)System.Data.EntityState.Modified;
                db.SaveChanges();
                // Ohjataan käyttäjä takaisin Index-näkymään.
                return RedirectToAction("Index");
            }
            // Jos malli ei ole validi, palautetaan muokkausnäkymä pelaajan tiedoilla.
            return View(pelaaja);
        }


        public ActionResult OmatKierrokset(int? golfkenttaId, DateTime? pelipaiva, string sortOrder = "date_asc", int sivu = 1)
        {
            // Määritetään sivukoko, eli kuinka monta kierrosta näytetään per sivu.
            int pageSize = 10;

            // Haetaan kaikki golfkentät pudotusvalikkoa varten.
            ViewBag.Golfkentat = new SelectList(db.Golfkentta.ToList(), "GolfkenttaID", "Nimi");

            // Tarkistetaan, onko käyttäjä kirjautunut sisään.
            if (Session["PelaajaID"] == null)
                return RedirectToAction("Login", "Home"); // Ohjataan kirjautumissivulle, jos ei ole sisäänkirjautunut

            // Haetaan kirjautuneen pelaajan ID Session-muuttujasta.
            int pelaajaID = (int)Session["PelaajaID"];

            // Haetaan pelaajan tiedot tietokannasta.
            var pelaaja = db.Pelaaja.FirstOrDefault(p => p.PelaajaID == pelaajaID);
            // Muodostetaan pelaajan nimi, jos pelaaja löytyy.
            string pelaajaNimi = pelaaja != null ? pelaaja.Etunimi + " " + pelaaja.Sukunimi : string.Empty; //

            // Haetaan pelaajan omat kierrokset tietokannasta, sisältäen golfkentän ja kierroksen tulokset.
            var omatKierrokset = db.Kierros
                .Include("Golfkentta")
                .Include("KierrosTulos")
                .Where(k => k.PelaajaID == pelaajaID) // Haetaan vain kirjautuneen pelaajan kierrokset.
                   .AsQueryable(); // Muutetaan IQueryable-muotoon, jotta voidaan lisätä hakuehtoja.

            // Jos golfkenttä on valittu, suodatetaan kierrokset sen perusteella.
            if (golfkenttaId.HasValue)
            {
                omatKierrokset = omatKierrokset.Where(k => k.GolfkenttaID == golfkenttaId.Value);              
            }
            // Jos pelipäivä on valittu, suodatetaan kierrokset sen perusteella.
            if (pelipaiva.HasValue)
            {
                var paivaAlku = pelipaiva.Value.Date;
                var paivaLoppu = pelipaiva.Value.Date.AddDays(1);

                omatKierrokset = omatKierrokset.Where(k => k.Pelipaivamaara >= paivaAlku && k.Pelipaivamaara < paivaLoppu);
                //Debug.WriteLine($"Suodatetaan pelipäivällä: {pelipaiva.Value.Date}");
            }

           // omatKierrokset = (sortOrder == "desc")
               // ? omatKierrokset.OrderByDescending(k => k.Pelipaivamaara)
                //: omatKierrokset.OrderBy(k => k.Pelipaivamaara);

            // Muutetaan tulokset sopivaan muotoon (KaikkiViewModel) ja lasketaan yhteistulos.
            var kaikkiTulokset = omatKierrokset
              .ToList() // Haetaan tulokset tietokannasta.
                    .Select(kierros => new KaikkiViewModel
                    {
                        KierrosID = kierros.KierrosID,
                        PelaajaNimi = kierros.Pelaaja.Etunimi + " " + kierros.Pelaaja.Sukunimi,
                        Golfkentta = kierros.Golfkentta.Nimi,
                        Pelipaiva = kierros.Pelipaivamaara,
                        Yhteistulos = kierros.KierrosTulos.Sum(kt => kt.Lyonnit) // Lasketaan kierroksen kokonaistulos.
                    })
              .ToList();

            switch (sortOrder)
            {
                case "total_desc":
                    kaikkiTulokset = kaikkiTulokset.OrderByDescending(k => k.Yhteistulos).ToList();
                    break;
                case "total_asc":
                    kaikkiTulokset = kaikkiTulokset.OrderBy(k => k.Yhteistulos).ToList();
                    break;
                case "date_desc":
                    kaikkiTulokset = kaikkiTulokset.OrderByDescending(k => k.Pelipaiva).ToList();
                    break;
                case "date_asc":
                default:
                    kaikkiTulokset = kaikkiTulokset.OrderBy(k => k.Pelipaiva).ToList();
                    break;
            }

            // Lasketaan kokonaismäärä ja sivujen määrä.
            int totalItems = kaikkiTulokset.Count;
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize);
            // Otetaan vain valitulla sivulla näytettävät tulokset.
            var sivutettuTulokset = kaikkiTulokset
                 .Skip((sivu - 1) * pageSize)
                 .Take(pageSize)
                 .ToList();

            // Haetaan pienin yhteistulos (paras tulos) ja siihen liittyvä kierrosID.
            int? pieninYhteistulos = kaikkiTulokset.Any() ? kaikkiTulokset.Min(t => t.Yhteistulos) : (int?)null;
            int? parasKierrosId = kaikkiTulokset
              .Where(t => t.Yhteistulos == pieninYhteistulos)
              .Select(t => (int?)t.KierrosID)
              .FirstOrDefault();

            // Luodaan ViewModel, joka sisältää kaiken tarvittavan tiedon näkymälle.
            var viewModel = new KierrosIndexViewModel
            {
                Kierrokset = sivutettuTulokset,
                PieninYhteistulos = pieninYhteistulos,
                ParasKierrosId = parasKierrosId,
                Golfkentat = db.Golfkentta.ToList(), // Golfkenttien pudotusvalikkoa varten
                ValittuGolfkenttaId = golfkenttaId,
                ValittuPelipaiva = pelipaiva,
                PelaajaNimi = pelaajaNimi,
                NykyinenSivu = sivu,
                SivujaYhteensa = totalPages
            };

            // Lähetetään golfkentät ja pelipäivä näkymälle.
            ViewBag.Golfkentat = new SelectList(db.Golfkentta.ToList(), "GolfkenttaID", "Nimi");
            ViewBag.Pelipaiva = pelipaiva?.ToString("yyyy-MM-dd");
            ViewBag.SortOrder = sortOrder;

            // Lähetetään kirjautumistila näkymälle.
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else ViewBag.LoggedStatus = "In";
            
            return View(viewModel);
        }

        public ActionResult Poista(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Kierros kierros = db.Kierros.Find(id);
            if (kierros == null)
            {
                return HttpNotFound();
            }

            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else ViewBag.LoggedStatus = "In";

            return View(kierros);
        }

        // POST: Joukkues/Delete/5
        [HttpPost, ActionName("Poista")]
        [ValidateAntiForgeryToken]
        public ActionResult PoistaConfirmed(int id)
        {
            Kierros kierros = db.Kierros
        .Include("KierrosTulos")
        .Include("KierrosOsallistujat")
        .SingleOrDefault(k => k.KierrosID == id);

            if (kierros == null)
            {
                return HttpNotFound();
            }

            // Poistetaan ensin kaikki kierroksen tulokset
            foreach (var tulos in kierros.KierrosTulos.ToList())
            {
                db.KierrosTulos.Remove(tulos);
            }
            foreach (var osallistuja in kierros.KierrosOsallistujat.ToList())
            {
                db.KierrosOsallistujat.Remove(osallistuja);
            }
            // Poistetaan sitten itse kierros
            db.Kierros.Remove(kierros);
            db.SaveChanges();

            return RedirectToAction("OmatKierrokset");
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
        public ActionResult KierrosDetails(int id)
        {
            using (GolfTulosEntities db = new GolfTulosEntities())
            {
                // Haetaan kierros ja sen tulokset tietokannasta ID:n perusteella.
                var kierros = db.Kierros
              .Include("KierrosTulos.Reika") // Ladataan myös reikien tiedot, jotta niihin päästään käsiksi.
                    .SingleOrDefault(k => k.KierrosID == id); // Haetaan vain yksi kierros, jonka ID vastaa annettua ID:tä.

                // Jos kierrosta ei löydy, palautetaan "Ei löydy" -virhe.
                if (kierros == null)
                {
                    return HttpNotFound();
                }

                // Lasketaan kierroksen yhteistulos lyöntien summana.
                int yhteistulos = kierros.KierrosTulos.Sum(kt => kt.Lyonnit);

                // Luodaan näkymämalli (ViewModel), joka sisältää kierroksen tiedot ja tulokset.
                var model = new KierrosDetailsViewModel
                {
                    KierrosID = kierros.KierrosID,
                    PelaajaNimi = kierros.Pelaaja.Etunimi + " " + kierros.Pelaaja.Sukunimi, 
                    Golfkentta = kierros.Golfkentta.Nimi, 
                    Pelipaiva = kierros.Pelipaivamaara, 
                    Yhteistulos = yhteistulos, // Käytetään aiemmin laskettua yhteistulosta.
                    TulosPerReika = kierros.KierrosTulos // Muunnetaan kierroksen tulokset ReikaTulosViewModel-listaksi.
                        .OrderBy(kt => kt.Reika.ReikaNumero) // Järjestetään tulokset reiän numeron mukaan.
                        .Select(kt => new ReikaTulosViewModel
                        {
                            ReikaNumero = kt.Reika.ReikaNumero, // Haetaan reiän numero.
                            Par = kt.Reika.Par, // Haetaan reiän par-luku.
                            Lyonnit = kt.Lyonnit // Haetaan lyöntimäärä reiällä.
                        })
                .ToList() // Muutetaan tulos listaksi.
                };

                // Tarkistetaan kirjautumistila ja asetetaan ViewBag-muuttuja sen mukaan.
                if (Session["Kayttajatunnus"] == null)
                {
                    ViewBag.LoggedStatus = "Out";
                }
                else ViewBag.LoggedStatus = "In";

                
                return View(model);
            }
        }

        public ActionResult MuokkaaTuloksia(int kierrosId)
        {
            // Haetaan kierros tietokannasta kierrosId:n perusteella, sisältäen kierroksen tulokset ja reikien tiedot.
            var kierros = db.Kierros
                .Include("KierrosTulos.Reika")
                .FirstOrDefault(k => k.KierrosID == kierrosId);

            // Jos kierrosta ei löydy, palautetaan HttpNotFound -vastaus.
            if (kierros == null)
                return HttpNotFound();

            // Luodaan ReikaTulosMuokkausViewModel, joka sisältää kierroksen ID:n ja listan reikien tuloksista.
            var model = new ReikaTulosMuokkausViewModel
            {
                KierrosID = kierros.KierrosID,
                Reiät = kierros.KierrosTulos
                    .OrderBy(kt => kt.Reika.ReikaNumero) // Järjestetään reiät reikänumeron mukaan.
                    .Select(kt => new ReikaTulosEditViewModel
                    {
                        ReikaID = kt.ReikaID,
                        ReikaNumero = kt.Reika.ReikaNumero,
                        Par = kt.Reika.Par,
                        Lyonnit = kt.Lyonnit
                    }).ToList()
            };

            return View(model);
        }

        // [HttpPost] -attribuutti määrittää, että tämä toiminto käsittelee HTTP POST -pyyntöjä.
        // [ValidateAntiForgeryToken] -attribuutti suojaa Cross-Site Request Forgery (CSRF) -hyökkäyksiltä.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult MuokkaaTuloksia(ReikaTulosMuokkausViewModel model)
        {          
            if (ModelState.IsValid)
            {
                // Käydään läpi kaikki reiät mallissa.
                foreach (var reika in model.Reiät)
                {
                    // Haetaan vastaava tulos tietokannasta KierrosID:n ja ReikaID:n perusteella.
                    var tulos = db.KierrosTulos.FirstOrDefault(t => t.KierrosID == model.KierrosID && t.ReikaID == reika.ReikaID);

                    // Jos tulos löytyy tietokannasta, päivitetään lyöntimäärä.
                    if (tulos != null)
                    {
                        tulos.Lyonnit = reika.Lyonnit;
                    }
                }
              
                db.SaveChanges();

                // Ohjataan käyttäjä KierrosDetails-näkymään, jossa näytetään päivitetyt tiedot.
                return RedirectToAction("KierrosDetails", new { id = model.KierrosID });
            }

            // Jos malli ei ole validi, palautetaan käyttäjä takaisin muokkausnäkymään virheviestien kera.
            return View(model);
        }




    }
}
