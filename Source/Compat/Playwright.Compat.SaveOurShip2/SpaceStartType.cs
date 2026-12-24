namespace Rokk.Playwright.Compat.SaveOurShip2
{
    /// <summary>
    /// What kind of location the player starts on. The names match SoS2's own ShipStartFlags.
    /// </summary>
    /// <remarks>
    /// Don't use ShipStartFlags for fields, or for properties and methods that are virtual. The game checks all of our types as soon as Playwright is loaded,
    /// which needs those types to exist already, but they don't if SoS2 comes after Playwright in the mod list.
    /// Using it inside of a method is fine.
    /// </remarks>
    public enum SpaceStartType
    {
        Ship,
        Station
    }
}
