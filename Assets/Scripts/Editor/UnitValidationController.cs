using NightHotel.Game.Tests;
using UnityEditor;
using UnityEngine;

namespace NightHotel.Editor
{
    public static class UnitValidationController
    {
        [MenuItem("NightHotel/Validate Grid And Building Models")]
        public static void Validate()
        {
            UnitModelTests.Run();
            Debug.Log("GRID_BUILDING_MODEL_TESTS_PASSED");
        }
    }
}
