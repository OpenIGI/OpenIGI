using System.Runtime.CompilerServices;

// The title's presenter reads its internal simulation state. Other games and the host use public contracts.
[assembly: InternalsVisibleTo("OpenIGI.Presentation.Igi1")]
[assembly: InternalsVisibleTo("OpenIGI.Game.Tests")]
[assembly: InternalsVisibleTo("OpenIGI.Game.Igi1.Tests")]
[assembly: InternalsVisibleTo("OpenIGI.Desktop.Tests")]
[assembly: InternalsVisibleTo("OpenIGI.Simulation.Tests")]
[assembly: InternalsVisibleTo("OpenIGI.Parity.Tests")]
