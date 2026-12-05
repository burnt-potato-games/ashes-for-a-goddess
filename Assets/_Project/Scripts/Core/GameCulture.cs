// AI-assisted: Claude Code, 05.12.2026, the game runs with invariant culture (Merve 05.12: "the big I in HISTORY is without dot"): on a Turkish Windows, TextMeshPro's upper-case style and ToUpper() turned i into İ ("HİSTORY", "NİGHT"); invariant culture also keeps numbers with a dot. Reviewed by: pending.
using System.Globalization;
using UnityEngine;

namespace Ashes.Core
{
    public static class GameCulture
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void UseInvariant()
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        }
    }
}
