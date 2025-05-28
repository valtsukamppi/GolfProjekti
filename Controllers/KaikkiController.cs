using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Drawing.Printing;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using GolfProjekti.Models;
using GolfProjekti.ViewModel;

namespace GolfProjekti.Controllers
{
    public class KaikkiController : Controller
    {
        private GolfTulosEntities db = new GolfTulosEntities();

        // Hakee kaikkien pelaajien kierrokset ja niiden suodattamisen ja sivuttamisen.
        public ActionResult Index(int? golfkenttaId, DateTime? pelipaiva, string pelaajaNimi, string sortOrder = "asc", int sivu = 1)
        {
            int pageSize = 10; // Määritetään sivukoko

            // Haetaan kaikki kierrokset tietokannasta ja ladataan tarvittavat tiedot (Pelaaja, Golfkentta, KierrosTulos)
            var query = db.Kierros
                .Include("Pelaaja")
                .Include("Golfkentta")
                .Include("KierrosTulos")
                .AsQueryable();

            // Suodatetaan kierroksia golfkentän ID:n perusteella, jos annettu
            if (golfkenttaId.HasValue)
            {
                query = query.Where(k => k.GolfkenttaID == golfkenttaId.Value);
            }
            // Suodatetaan kierroksia pelipäivän perusteella, jos annettu
            if (pelipaiva.HasValue)
            {
                var paivaAlku = pelipaiva.Value.Date; // Haetaan päivän alku
                var paivaLoppu = pelipaiva.Value.Date.AddDays(1); // Haetaan päivän loppu (seuraava päivä 00:00)

                query = query.Where(k => k.Pelipaivamaara >= paivaAlku && k.Pelipaivamaara < paivaLoppu);
            }

            // Suodatetaan kierroksia pelaajan nimen perusteella, jos annettu
            if (!string.IsNullOrEmpty(pelaajaNimi))
            {
                string lower = pelaajaNimi.ToLower();
                query = query.Where(k => (k.Pelaaja.Etunimi + " " + k.Pelaaja.Sukunimi).ToLower().Contains(lower));
            }

            // Järjestetään pelipäivän mukaan
            query = (sortOrder == "desc")
                ? query.OrderByDescending(k => k.Pelipaivamaara)
                : query.OrderBy(k => k.Pelipaivamaara);

            // Muunnetaan tulokset ViewModel-muotoon
            var kaikkiTulokset = query
                .ToList()
                .Select(kierros => new KaikkiViewModel
                {
                    KierrosID = kierros.KierrosID,
                    PelaajaNimi = kierros.Pelaaja.Etunimi + " " + kierros.Pelaaja.Sukunimi,
                    Golfkentta = kierros.Golfkentta.Nimi,
                    Pelipaiva = kierros.Pelipaivamaara,
                    Yhteistulos = kierros.KierrosTulos.Sum(kt => kt.Lyonnit) // Lasketaan yhteistulos kierroksen tuloksista
                })
                .ToList();

            // Lasketaan sivutustiedot
            int totalItems = kaikkiTulokset.Count; // Haetaan kokonaismäärä
            int totalPages = (int)Math.Ceiling(totalItems / (double)pageSize); // Lasketaan sivujen määrä

            // Otetaan vain valitulla sivulla näytettävät tulokset
            var sivutettuTulokset = kaikkiTulokset
                .Skip((sivu - 1) * pageSize) // Ohitetaan aiemmat sivut
                .Take(pageSize) // Otetaan sivun kokoinen määrä tuloksia
                .ToList();

            // Haetaan pienin yhteistulos (jos tuloksia on)
            int? pieninYhteistulos = kaikkiTulokset.Any() ? kaikkiTulokset.Min(t => t.Yhteistulos) : (int?)null;

            // Luodaan ViewModel, joka sisältää sivutettavat tulokset ja muut tarvittavat tiedot
            var viewModel = new KierrosIndexViewModel
                {
                    Kierrokset = sivutettuTulokset,
                    PieninYhteistulos = pieninYhteistulos,
                    Golfkentat = db.Golfkentta.ToList(), // Golfkenttien pudotusvalikkoa varten
                    ValittuGolfkenttaId = golfkenttaId, // Säilytetään valittu golfkenttä
                    ValittuPelipaiva = pelipaiva, // Säilytetään valittu pelipäivä
                    PelaajaNimi = pelaajaNimi, // Säilytetään pelaajan nimi
                    NykyinenSivu = sivu, // Säilytetään nykyinen sivu
                    SivujaYhteensa = totalPages // Lähetetään sivujen kokonaismäärä
                };

            // Lähetetään tiedot näkymälle
            ViewBag.Golfkentat = new SelectList(db.Golfkentta.ToList(), "GolfkenttaID", "Nimi", golfkenttaId);           
            ViewBag.Pelipaiva = pelipaiva?.ToString("yyyy-MM-dd"); // Muotoillaan päivämäärä näkymälle sopivaan muotoon
            ViewBag.PelaajaNimi = pelaajaNimi;
            ViewBag.SortOrder = sortOrder;

            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else ViewBag.LoggedStatus = "In";

            // Palautetaan näkymä ViewModelin kanssa
            return View(viewModel);

        }

        // GET: Kaikki/KierrosDetails/5
        // Näyttää yksittäisen kierroksen tiedot ja tulokset
        public ActionResult KierrosDetails(int id)
        {
            using (GolfTulosEntities db = new GolfTulosEntities())
            {
                // Haetaan kierros ID:n perusteella ja ladataan reikien tiedot
                var kierros = db.Kierros
                     .Include("KierrosTulos.Reika") // Ladataan myös reikien tiedot
                     .SingleOrDefault(k => k.KierrosID == id);

                // Jos kierrosta ei löydy, palautetaan HttpNotFound
                if (kierros == null)
                {
                    return HttpNotFound();
                }

                // Lasketaan yhteistulos kierroksen tuloksista
                int yhteistulos = kierros.KierrosTulos.Sum(kt => kt.Lyonnit);

                // Muodostetaan ViewModel kierroksen tiedoista
                var model = new KierrosDetailsViewModel
                {
                    KierrosID = kierros.KierrosID,
                    PelaajaNimi = kierros.Pelaaja.Etunimi + " " + kierros.Pelaaja.Sukunimi,
                    Golfkentta = kierros.Golfkentta.Nimi,
                    Pelipaiva = kierros.Pelipaivamaara,
                    Yhteistulos = yhteistulos,
                    TulosPerReika = kierros.KierrosTulos // Muodostetaan lista reikien tuloksista
                        .OrderBy(kt => kt.Reika.ReikaNumero) // Järjestetään reiän numeron mukaan
                        .Select(kt => new ReikaTulosViewModel // Muunnetaan tulokset ReikaTulosViewModel-muotoon
                        {
                            ReikaNumero = kt.Reika.ReikaNumero,
                            Par = kt.Reika.Par,
                            Lyonnit = kt.Lyonnit
                        })
                        .ToList()
                };

                if (Session["Kayttajatunnus"] == null)
                {
                    ViewBag.LoggedStatus = "Out";
                }
                else ViewBag.LoggedStatus = "In";

                return PartialView("_KierrosDetails", model); // Käytetään PartialViewia
            }
        }



    }
}
