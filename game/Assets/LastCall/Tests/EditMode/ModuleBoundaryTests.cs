using System.Linq;
using LastCall.Core;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace LastCall.Tests.EditMode
{
    /// <summary>Fails when a module reaches across a boundary it should not.</summary>
    public sealed class ModuleBoundaryTests
    {
        [Test]
        public void CoreDependsOnNothingOfOurs_OrUnitys()
        {
            var bad = typeof(SeededRandom).Assembly.GetReferencedAssemblies().Select(a => a.Name)
                .Where(n => n.StartsWith("UnityEngine") || n.StartsWith("UnityEditor") || n.StartsWith("LastCall"));
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void RuntimeCodeNeverReferencesEditorCode()
        {
            var bad = CompilationPipeline.GetAssemblies(AssembliesType.Player)
                .Where(a => a.name.StartsWith("LastCall"))
                .SelectMany(a => a.assemblyReferences.Select(r => (a.name, r.name)))
                .Where(p => p.Item2.EndsWith(".Editor"));
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void SeededRandomMatchesDotnetInsideUnity() =>
            Assert.That(new SeededRandom(1234567UL).NextUInt64(), Is.EqualTo(6457827717110365317UL));
    }
}
