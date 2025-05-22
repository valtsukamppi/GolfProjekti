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
    public class KierrosController : Controller
    {
        private GolfTulosEntities db = new GolfTulosEntities();
     
        public ActionResult Create()
        {
            // Tarkistetaan onko käyttäjä kirjautunut.
            if (Session["PelaajaID"] == null)
            {
                // Jos ei ole kirjautunut, ohjataan Login-sivulle.
                return RedirectToAction("Login", "Home", new { returnUrl = Url.Action("Create", "Kierros") });
            }

            // Haetaan golfkentät tietokannasta ja lähetetään ne näkymälle.
            var kentat = db.Golfkentta.ToList();
            ViewBag.GolfkenttaID = new SelectList(kentat, "GolfkenttaID", "Nimi");
            ViewBag.Golfkentat = kentat; // Tämä tarvitaan kortteja varten

            ViewBag.LoggedStatus = Session["Kayttajatunnus"] == null ? "Out" : "In";
            return View();
        }

        // POST: Kierros/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to, for 
        // more details see https://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "KierrosID,PelaajaID,GolfkenttaID,Pelipaivamaara")] Kierros kierros)
        {
            // Tarkistetaan onko käyttäjä kirjautunut.
            if (Session["PelaajaID"] == null)
                return RedirectToAction("Login", "Home");

            // Asetetaan kierroksen pelaajan ID ja pelipäivämäärä.
            kierros.PelaajaID = (int)Session["PelaajaID"];
            kierros.Pelipaivamaara = DateTime.Now;

            // Jos malli on validi, tallennetaan kierros tietokantaan.
            if (ModelState.IsValid)
            {
                db.Kierros.Add(kierros);
                db.SaveChanges();
                // Ohjataan käyttäjä tulosten syöttämiseen.
                return RedirectToAction("SyotaTulokset", "Kierros", new { kierrosId = kierros.KierrosID });
            }

            // Jos malli ei ole validi, lähetetään golfkentät uudelleen näkymälle.
            ViewBag.GolfkenttaID = new SelectList(db.Golfkentta, "GolfkenttaID", "Nimi", kierros.GolfkenttaID);

            return View(kierros);
        }


        // GET: KierrosTulos/SyotaTulokset
        // Näyttää näkymän kierroksen tulosten syöttämiseen.

        public ActionResult SyotaTulokset(int kierrosId)
        {
            // Haetaan kierros tietokannasta kierrosId:n perusteella.
            var kierros = db.Kierros.Include("Golfkentta").FirstOrDefault(k => k.KierrosID == kierrosId);
            // Jos kierrosta ei löydy, palautetaan HttpNotFound.
            if (kierros == null)
                return HttpNotFound();

            // Haetaan reiät kyseiselle golfkentälle.
            var reiät = db.Reika
                .Where(r => r.GolfkenttaID == kierros.GolfkenttaID)
                .OrderBy(r => r.ReikaNumero) // Järjestetään reiän numeron mukaan.
                .ToList();

            // Luodaan malli näkymälle, joka sisältää kierroksen ID:n ja reiät tulostietoineen.
            var malli = new SyotaTuloksetViewModel
            {
                KierrosID = kierrosId,
                Reikatulokset = reiät.Select(r => new KierrosTulosViewModel
                {
                    ReikaID = r.ReikaID,
                    ReikaNumero = r.ReikaNumero,
                    Par = r.Par,
                    Lyonnit = 0 // Alustetaan lyönnit nollaksi.
                }).ToList()
            };
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else ViewBag.LoggedStatus = "In";
            // Palautetaan näkymä mallin kanssa.
            return View(malli);
        }       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SyotaTulokset(SyotaTuloksetViewModel model)
        {
            // Jos malli on validi, tallennetaan tulokset tietokantaan.
            if (ModelState.IsValid)
            {
                foreach (var tulos in model.Reikatulokset)
                {
                    var kierrosTulos = new KierrosTulos
                    {
                        KierrosID = model.KierrosID,
                        ReikaID = tulos.ReikaID,
                        Lyonnit = tulos.Lyonnit
                    };
                    db.KierrosTulos.Add(kierrosTulos);
                }

                db.SaveChanges();
                // Ohjataan käyttäjä omille kierroksille.
                return RedirectToAction("OmatKierrokset", "Pelaajas");
            }
            // Jos malli ei ole validi, palautetaan näkymä mallin kanssa.
            return View(model);
        }

        // GET: /Kierros/PeruutaKierros/5
        // Poistaa kierroksen ja siihen liittyvät tulokset.
        public ActionResult PeruutaKierros(int kierrosId)
        {
            // Tarkistetaan onko käyttäjä kirjautunut.
            if (Session["PelaajaID"] == null)
            {
                return RedirectToAction("Login", "Home");
            }

            // Haetaan kierros tietokannasta ID:n perusteella.
            var kierros = db.Kierros.Find(kierrosId);
            // Tarkistetaan onko kierros olemassa ja onko se käyttäjän kierros.
            if (kierros == null || kierros.PelaajaID != (int)Session["PelaajaID"])
            {
                return HttpNotFound(); // Tai jokin muu virheenkäsittely
            }

            // Poistetaan kaikki tähän kierrokseen liittyvät KierrosTulos-tiedot ensin
            var kierrosTulokset = db.KierrosTulos.Where(kt => kt.KierrosID == kierrosId);
            db.KierrosTulos.RemoveRange(kierrosTulokset);

            // Poistetaan sitten itse Kierros-entiteetti
            db.Kierros.Remove(kierros);
            db.SaveChanges();

            // Ohjataan käyttäjä takaisin haluamallesi sivulle (esim. omat kierrokset)
            return RedirectToAction("OmatKierrokset", "Pelaajas");
        }

    }
}
