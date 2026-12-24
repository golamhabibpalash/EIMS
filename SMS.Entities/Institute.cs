using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Threading.Tasks;

namespace SMS.Entities
{
    public class Institute :CommonProps
    {
        [Display(Name ="Institute Name")]
        public string Name { get; set; }
        /// <summary>Optional name in Bangla, shown instead of <see cref="Name"/> to users who chose Bangla.</summary>
        [StringLength(300), Display(Name = "Institute Name (Bangla)")]
        public string NameBangla { get; set; }
        [Display(Name ="Short Name")]
        public string ShortName { get; set; }
        /// <summary>
        /// The name the SchoolBD mobile app shows for this school (login header, app bar).
        /// Optional: when blank the app uses <see cref="Name"/>, then its own "SchoolBD".
        /// Column added by Resources/sql/Institute_AppName_*.sql (SchemaBootstrapper).
        /// </summary>
        [StringLength(100), Display(Name ="Mobile App Name")]
        public string AppName { get; set; }
        public string EIIN { get; set; }
        [Display(Name ="Branch Name")]
        public string BranchName { get; set; }
        [Phone,Display(Name ="Phone(1)")]
        public string Phone1 { get; set; }
        [Phone, Display(Name = "Phone(2)")]
        public string Phone2 { get; set; }
        [EmailAddress]
        public string Email { get; set; }
        public string Slogan { get; set; }
        public string Logo { get; set; }
        [Display(Name ="Title Icon")]
        public string FavIcon { get; set; }

        public string Address { get; set; }
        public string Banner { get; set; }

        [Display(Name ="Institute Opening Time")]
        public DateTime StartingTime { get; set; }

        [Display(Name = "Institute Closing Time")]
        public DateTime ClosingTime { get; set; }

        [Display(Name = "Late Time")]
        public DateTime LateTime { get; set; }
    }
}
