using NUnit.Framework;
using SimsBabi.Core;

/// <summary>Les enfants sont masqués dans le jeu, mais leurs règles restent testées pour le jour de leur retour.</summary>
[SetUpFixture]
public class ShowChildren
{
    [OneTimeSetUp]
    public void Show() => Family.IsShown = true;
}
