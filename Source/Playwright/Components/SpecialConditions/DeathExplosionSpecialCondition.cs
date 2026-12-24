using HarmonyLib;
using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.UI;
using Rokk.Playwright.Utilities;
using System.Collections.Generic;
using System.Linq;

using Verse;

namespace Rokk.Playwright.Components.SpecialConditions
{
    public class DeathExplosionSpecialCondition : SpecialConditionComponent
    {
        public override string Id => "SpecialConditions.DeathExplosion";

        public float Radius = 5.9f;
        private string RadiusBuffer = "5.9";
        public DamageDef Damage = DamageDefOf.Bomb;

        private string DamageLabel => Damage != null ? Damage.LabelCap.ToString() : "-";

        private List<DamageDef> AllowedDamageTypes => new List<DamageDef>()
        {
            DamageDefOf.Bomb,
            DamageDefOf.Flame
        };

        public override void DoSettingsContents(Listing_AutoFitVertical specialConditionContentListing)
        {
            specialConditionContentListing.Label("Playwright.Components.SpecialConditions.DeathExplosion.Radius".Translate());
            specialConditionContentListing.TextFieldNumeric(ref Radius, ref RadiusBuffer, 0f);

            if (Damage == null)
            {
                Damage = DamageDefOf.Bomb;
            }
            specialConditionContentListing.Label("Playwright.Components.SpecialConditions.DeathExplosion.Damage".Translate());
            if (specialConditionContentListing.ButtonText(DamageLabel))
            {
                var options = new List<FloatMenuOption>();
                foreach (DamageDef damageDef in AllowedDamageTypes)
                {
                    options.Add(new FloatMenuOption(damageDef.LabelCap, () => Damage = damageDef));
                }
                PlaywrightUtils.OpenFloatMenu(options);
            }
        }

        public override void MutateScenario(Scenario scenario, List<ScenPart> scenarioParts)
        {
            scenarioParts.Add(ScenPartUtils.MakeOnPawnDeathExplodePart(Damage, Radius));
        }

        public override bool TryImport(ScenarioImportContext context)
        {
            ScenPart_OnPawnDeathExplode part = context.RemainingOfDef<ScenPart_OnPawnDeathExplode>(DefOfs.ScenPartDefOf.OnPawnDeathExplode).FirstOrDefault();
            if (part == null)
            {
                return false;
            }
            Damage = (DamageDef)AccessTools.Field(typeof(ScenPart_OnPawnDeathExplode), "damage").GetValue(part) ?? DamageDefOf.Bomb;
            Radius = (float)AccessTools.Field(typeof(ScenPart_OnPawnDeathExplode), "radius").GetValue(part);
            RadiusBuffer = Radius.ToString();
            return context.TryClaim(this);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref Radius, nameof(Radius), 5.9f);
            Scribe_Defs.Look(ref Damage, nameof(Damage));
        }
    }
}
