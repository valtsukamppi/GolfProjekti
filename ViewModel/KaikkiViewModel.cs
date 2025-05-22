using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class KaikkiViewModel
	{
        public int KierrosID { get; set; }
        public string PelaajaNimi { get; set; }
        public string Golfkentta { get; set; }
        public DateTime Pelipaiva { get; set; }
        public int Yhteistulos { get; set; }
    }
}