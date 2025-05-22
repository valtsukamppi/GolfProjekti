using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class MonenPelaajanTuloksetViewModel
	{
        public int KierrosID { get; set; }
        public List<PelaajanTulosViewModel> Pelaajatulokset { get; set; }
 
    }
    public class PelaajanTulosViewModel
    {
        public int KierrosID { get; set; }
        public int PelaajaID { get; set; }
        public string PelaajaNimi { get; set; }
        public List<KierrosTulosViewModel> Reikatulokset { get; set; }
    }

}