using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace GolfProjekti.ViewModel
{
	public class CreateManyViewModel
	{
        [Required]
        [Display(Name = "Kenttä")]
        public int GolfkenttaID { get; set; }

        [Display(Name = "Valitut pelaajat")]
        public List<int> ValitutPelaajaIDt { get; set; } = new List<int>();
    }
}