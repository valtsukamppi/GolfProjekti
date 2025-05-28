using GolfProjekti.Models;
using GolfProjekti.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Data.Entity;

namespace GolfProjekti.Controllers
{
    public class HomeController : Controller
    {
        private GolfTulosEntities db = new GolfTulosEntities();

        public ActionResult Index()
        {
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else
            {
                ViewBag.LoggedStatus = "In";
            }

            // Uusimmat lisätyt kentät. 5 näkyvillä 
            var uusimmatKentat = db.Golfkentta
                .OrderByDescending(k => k.LisaysPvm) 
                .Take(5)
                .ToList();

            // Paihaiten 3 arvosteluinta kenttää
            var topArvostelut = db.Arvostelu
                .GroupBy(a => a.GolfkenttaID)
                .Select(g => new TopArvosteluViewModel
                {
                    Golfkentta = g.FirstOrDefault().Golfkentta,
                    Keskiarvo = g.Average(a => a.Arvosana),
                    Arvosteluja = g.Count()
                })
                .OrderByDescending(g => g.Keskiarvo)
                .ThenByDescending(g => g.Arvosteluja)
                .Take(3)
                .ToList();

            // Viimeisimmät 5 arvostelua
            var uusimmatArvostelut = db.Arvostelu
                .OrderByDescending(a => a.Arvostelupaivamaara)
                .Take(5)
                .ToList();

            var nyt = DateTime.Now;

            //meneillään olevat kilpailut 
            var menevatKilpailut = db.Kilpailu
                .Include(k => k.Golfkentta)
                .Where(k => k.Alkupaivamaara <= nyt && k.Loppupaivamaara >= nyt)
                .OrderBy(k => k.Alkupaivamaara)
                .ToList();

            //Tulevat kilpailut
            var tulevatKilpailut = db.Kilpailu
                .Include(k => k.Golfkentta)
                .Where(k => k.Alkupaivamaara > nyt)
                .OrderBy(k => k.Alkupaivamaara)
                .ToList();

            ViewBag.UusimmatKentat = uusimmatKentat;
            ViewBag.TopArvostelut = topArvostelut;
            ViewBag.UusimmatArvostelut = uusimmatArvostelut;
            ViewBag.MenevatKilpailut = menevatKilpailut;
            ViewBag.TulevatKilpailut = tulevatKilpailut;

            return View();
        }

        public ActionResult About()
        {
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else
            {
                ViewBag.LoggedStatus = "In";
            }
            return View();
        }

        public ActionResult Contact()
        {
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
            }
            else
            {
                ViewBag.LoggedStatus = "In";
            }
            return View();

        }         
        public ActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                using (GolfTulosEntities db = new GolfTulosEntities())
                {
                    using (var transaction = db.Database.BeginTransaction())
                    {
                        try
                        {
                            // Luodaan uusi pelaaja
                            Pelaaja uusiPelaaja = new Pelaaja
                            {
                                Etunimi = model.Etunimi,
                                Sukunimi = model.Sukunimi,
                                Syntymaaika = model.SyntymaAika,
                                Sahkoposti = model.Sahkoposti
                            };
                            db.Pelaaja.Add(uusiPelaaja);
                            db.SaveChanges();

                            Console.WriteLine($"Uusi PelaajaID: {uusiPelaaja.PelaajaID}");

                            // Luodaan käyttäjätunnus ja salasana Login-tauluun
                            Login uusiLogin = new Login
                            {
                                Kayttajatunnus = model.Kayttajatunnus,
                                SalasanaHash = model.Salasana,
                                PelaajaID = uusiPelaaja.PelaajaID
                            };
                            db.Login.Add(uusiLogin);
                            db.SaveChanges();

                            // Hyväksytään transaktio
                            transaction.Commit();

                            ViewBag.Message = "Rekisteröityminen onnistui!";
                            return RedirectToAction("Login", "Home");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Virhe: {ex.Message}");
                            transaction.Rollback();
                            ViewBag.Message = "Rekisteröityminen epäonnistui. Yritä uudelleen.";
                        }
                    }
                }
            }
            ViewBag.LoggedStatus = "Out";
            return View(model);

        }
        public ActionResult Login(string returnUrl)
        {
            if (Session["Kayttajatunnus"] == null)
            {
                ViewBag.LoggedStatus = "Out";
                Session["ProfiilikuvaUrl"] = "/Images/default_profile.png"; // oletuskuva
            }
            else
            {
                ViewBag.LoggedStatus = "In";
            }

            if (Request.UrlReferrer != null)
            {
                TempData["TakaisinUrl"] = Request.UrlReferrer.ToString();
            }
            //Käyttäjä palautuu alkuperäiselle sivulle jos on ollut kirjatumista vaativa sivu.
            ViewBag.ReturnUrl = returnUrl;

            return View();
        }
        [HttpPost]
        public ActionResult Authorize(Login LoginModel, string returnUrl)
        {
            using (GolfTulosEntities db = new GolfTulosEntities())
            {
                var LoggedUser = db.Login.SingleOrDefault(x => x.Kayttajatunnus == LoginModel.Kayttajatunnus);

                if (LoggedUser == null || LoggedUser.SalasanaHash != LoginModel.SalasanaHash)
                {
                    ViewBag.LoginMessage = "Login unsuccessful";
                    ViewBag.LoggedStatus = "Out";
                    LoginModel.LoginErrorMessage = "Tuntematon käyttäjätunnus tai salasana.";
                    return View("Login", LoginModel);
                }

                // Kirjautuminen onnistui tallentaa sessioon käyttätunniksen ja pelaajaID
                Session["Kayttajatunnus"] = LoggedUser.Kayttajatunnus;
                Session["PelaajaID"] = LoggedUser.PelaajaID;

                // Haetaan profiilikuva ja tallennetaan sessioon koko polku
                var pelaaja = db.Pelaaja.FirstOrDefault(p => p.PelaajaID == LoggedUser.PelaajaID);

                // Tarkistetaan, löytyikö pelaaja ja onko hänen Kuva-ominaisuutensa (profiilikuvan polku) olemassa ja ei tyhjä.
                if (pelaaja != null && !string.IsNullOrEmpty(pelaaja.Kuva))
                {
                    // Jos pelaaja löytyy ja hänellä on kuva, muodostetaan täydellinen kuvapolku.
                    // Kuvat sijaitsevat "Images/Pelaajat/" -kansiossa sovelluksen juurihakemistossa.
                    string kuvaPolku = "/Images/Pelaajat/" + pelaaja.Kuva;
                    Session["Profiilikuva"] = pelaaja.Kuva;
                    Session["ProfiilikuvaUrl"] = kuvaPolku;
                }
                else
                {
                    // Jos pelaajaa ei löydy tai hänellä ei ole kuvaa, asetetaan sessiomuuttujat nulliksi.
                    Session["Profiilikuva"] = null;
                    Session["ProfiilikuvaUrl"] = null;
                }

                if (pelaaja != null && pelaaja.Kuva != null)
                {
                    // Jos pelaaja löytyy ja hänellä on kuva (tässä tarkistetaan vain null, ei tyhjää merkkijonoa),
                    // asetetaan "ProfiilikuvaUrl" sessioon.
                    Session["ProfiilikuvaUrl"] = pelaaja.Kuva; // Tämä on esim. "/Images/Pelaajat/youtube-7594973_1280.jpg"
                }
                else
                {
                    // Jos pelaajaa ei löydy tai hänellä ei ole kuvaa, asetetaan oletuskuvan polku sessioon.
                    Session["ProfiilikuvaUrl"] = "/Images/default_profile.png"; // Oletuskuva
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    // Jos palautus-URL on olemassa ja on paikallinen URL, ohjaa käyttäjä siihen.
                    return Redirect(returnUrl);
                }             

                return RedirectToAction("Index", "Home");             
            }
        }
        public ActionResult LogOut()
        {
            Session.Abandon(); //lopetetaan session
            ViewBag.LoggedStatus = "Out"; //Status on Out
            ViewBag.ProfilePicture = null; //nollataan kuva
            return RedirectToAction("Index", "Home");// takaisin kotisivulle

        }

    }
}