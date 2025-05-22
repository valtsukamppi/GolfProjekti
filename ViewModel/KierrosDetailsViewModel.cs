using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class KierrosDetailsViewModel
	{
        public int KierrosID { get; set; }
        public string PelaajaNimi { get; set; }
        public string Golfkentta { get; set; }
        public DateTime Pelipaiva { get; set; }
        public int Yhteistulos { get; set; }
        public List<ReikaTulosViewModel> TulosPerReika { get; set; }
    }
    public class ReikaTulosViewModel
    {
        public int ReikaNumero { get; set; }
        public int Par { get; set; }
        public int Lyonnit { get; set; }
    }
}