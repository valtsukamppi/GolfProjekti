using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class GolfkenttaCreateViewModel
	{
        [Required(ErrorMessage = "Kentän nimi on pakollinen.")]
        public string Nimi { get; set; }
        [Required(ErrorMessage = "Sijainti on pakollinen.")]
        public string Sijainti { get; set; }
        public string Kuvaus { get; set; }
        [Url(ErrorMessage = "Anna kelvollinen URL.")]
        public string GoogleMapsUrl { get; set; }
        public List<ReikaViewModel> Reiät { get; set; } = new List<ReikaViewModel>();
    }
    public class ReikaViewModel
    {
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int? Pituus { get; set; }
    }
}