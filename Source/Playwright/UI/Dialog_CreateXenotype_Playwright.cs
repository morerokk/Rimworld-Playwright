using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Verse;

namespace Rokk.Playwright.UI
{
    public class Dialog_CreateXenotype_Playwright : Dialog_CreateXenotype
    {
        public Dialog_CreateXenotype_Playwright(int index, Action callback) : base(index, callback)
        {
        }

        protected override string AcceptButtonLabel => "Save".Translate();
    }
}
