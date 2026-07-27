using RimWorld;
using System;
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
