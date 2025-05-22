using GolfProjekti.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class KierrosIndexViewModel
	{
        public List<KaikkiViewModel> Kierrokset { get; set; }
        public int? PieninYhteistulos { get; set; }
        public int? ParasKierrosId { get; set; }
        public List<Golfkentta> Golfkentat { get; set; } // Golfkenttien pudotusvalikkoa varten
        public int? ValittuGolfkenttaId { get; set; }
        public DateTime? ValittuPelipaiva { get; set; }
        public string PelaajaNimi { get; set; }
        public int NykyinenSivu { get; set; }
        public int SivujaYhteensa { get; set; }
    }
}