using TWAUMM.Villages;

namespace TWAUMM.Utility
{
    public class Continent
    {
        public static UInt64 ContinentFromVillage(Village village)
        {
            UInt64 x = village.coords.Item1 / 100u;
            UInt64 y = village.coords.Item2 / 100u;
            return (y * 10) + x;
        }

        public static UInt64 ContinentCountToDraw(float worldLength)
        {
            return (UInt64)Math.Floor(worldLength) * (UInt64)Math.Floor(worldLength);
        }
    }
}
