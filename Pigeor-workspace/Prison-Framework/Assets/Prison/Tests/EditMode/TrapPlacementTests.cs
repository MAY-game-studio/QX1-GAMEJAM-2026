using NUnit.Framework;
using Prison.Runtime;
using UnityEngine;

namespace Prison.Tests
{
    public sealed class TrapPlacementTests
    {
        private GameObject host, template;
        private TrapPlacementService service;
        private GameConfig config;
        private TrapDefinition definition;
        [SetUp] public void Setup()
        {
            host = new GameObject("Test placement"); service = host.AddComponent<TrapPlacementService>();
            template = new GameObject("Test template"); template.AddComponent<SpriteRenderer>();
            definition = ScriptableObject.CreateInstance<TrapDefinition>(); definition.category = TrapCategory.Manual;
            definition.prefab = template.AddComponent<PulseTrap>(); config = ScriptableObject.CreateInstance<GameConfig>();
        }
        [TearDown] public void Cleanup()
        { Object.DestroyImmediate(host); Object.DestroyImmediate(template); Object.DestroyImmediate(definition); Object.DestroyImmediate(config); }
        [Test] public void ManualSpacingIsEnforcedAtServiceBoundary()
        {
            Assert.NotNull(service.Place(definition,new Vector2(6,1),Vector2.right,config));
            Assert.IsNull(service.Place(definition,new Vector2(9,1),Vector2.right,config));
            Assert.NotNull(service.Place(definition,new Vector2(11,1),Vector2.right,config));
            Assert.AreEqual(2,service.Actors.Count);
        }
        [Test] public void NearestUsesDistanceNotInsertionOrder()
        {
            var left = service.Place(definition,new Vector2(6,1),Vector2.right,config);
            var right = service.Place(definition,new Vector2(16,1),Vector2.right,config);
            Assert.AreSame(right,service.NearestManual(new Vector2(15,1)));
            Assert.AreSame(left,service.NearestManual(new Vector2(2,1)));
        }
        [Test] public void MissingDefinitionIsRejected()
        { Assert.IsFalse(service.CanPlace(null,Vector2.zero,1,4,out _)); Assert.IsNull(service.NearestManual(Vector2.zero)); }
    }
}
