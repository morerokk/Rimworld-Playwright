using RimWorld;
using Rokk.Playwright.Composer;
using Rokk.Playwright.Utilities;
using System;
using Verse;

namespace Rokk.Playwright.UI
{
    public class Dialog_PlaywrightList_Save : Dialog_PlaywrightFileList
    {
        private PlaywrightStructure Playwright;
        private Action OnSaved;

        protected override bool ShouldDoTypeInField => true;

        /// <param name="onSaved">Called after the playwright has been successfully written to disk. Not called if the player cancels.</param>
        public Dialog_PlaywrightList_Save(PlaywrightStructure playwright, Action onSaved = null)
        {
            this.Playwright = playwright;
            this.OnSaved = onSaved;
            this.interactButLabel = "OverwriteButton".Translate();
            // Origin can be null after loading a playwright whose origin is unavailable
            this.typingName = this.Playwright.Origin?.NameTranslated ?? this.Playwright.Name ?? string.Empty;
        }

        protected override void DoFileInteraction(string fileName)
        {
            fileName = GenFile.SanitizedFileName(fileName);
            string savePath = PlaywrightUtils.PlaywrightFolderPath + "/" + fileName;
            if (!savePath.EndsWith(PlaywrightUtils.PlaywrightExtension))
            {
                savePath += PlaywrightUtils.PlaywrightExtension;
            }

            LongEventHandler.QueueLongEvent(() =>
            {
                SaveFile(savePath);
                OnSaved?.Invoke();
            }, "SavingLongEvent", false,
            (Exception e) =>
            {
                Log.Error("[Playwright] Error while saving your Playwright to a file: " + e.Message);
            });

            Messages.Message("SavedAs".Translate(fileName), MessageTypeDefOf.SilentInput, false);
            this.Close();
        }

        private void SaveFile(string savePath)
        {
            SafeSaver.Save(savePath, DocumentElementName, () =>
            {
                ScribeMetaHeaderUtility.WriteMetaHeader();
                Scribe_Deep.Look(ref Playwright, nameof(Playwright));
            });
        }
    }
}
