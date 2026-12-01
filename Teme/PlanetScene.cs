// Varianta C: planeta
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema – Varianta C: Planeta procedurală interactivă.
/// </summary>
public sealed class PlanetScene : Scene
{
    private const string NewPlanetAction = "planetă: sămânță nouă";
    private const string ToggleCloudsAction = "nori: ascunde / arată";

    private Material _planetMaterial = null!;
    private SceneObject _planetObj = null!;

    private Tween _seedTween = null!;
    private Tween _cloudOpacityTween = null!;
    private bool _cloudsVisible = true;
    private int _planetNumber = 1;

    private readonly Random _random = new();

    public override string Name => "planeta";

    public override IEnumerable<string> ActionNames => new[] { NewPlanetAction, ToggleCloudsAction };

    public override string Status => $"planeta #{_planetNumber} | nori: {(_cloudsVisible ? "porniți" : "opriți")}";

    protected override void Load(Input input)
    {
        // Camera centrată pe planetă, la distanță potrivită
        CameraPosition = new Vector3(0.0f, 0.6f, 4.2f);
        CameraTarget = Vector3.Zero;

        input.Bind(NewPlanetAction, Keys.G);
        input.Bind(ToggleCloudsAction, Keys.Space);

        // Sferă cu subdiviziuni suficiente pentru o siluetă perfect rotundă
        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.4f, 64, 32));

        // Materialul planetei (folosește procedural.vert + planet.frag)
        _planetMaterial = AddMaterial("planeta", "procedural.vert", "planet.frag")
            .Param("uScale", 1.2f, 6.0f, 2.6f)
            .Param("uSeaLevel", 0.25f, 0.70f, 0.48f)
            .Param("uIceLatitude", 0.55f, 1.00f, 0.78f)
            .Param("uCloudDensity", 0.00f, 0.85f, 0.46f)
            .Param("uCloudSpeed", 0.00f, 0.50f, 0.06f);

        Vector3 initialSeed = new(3.1f, 7.4f, 1.9f);
        _planetMaterial.Uniforms.Set("uSeed", initialSeed);
        _planetMaterial.Uniforms.Set("uCloudOpacity", 1.0f);

        _seedTween = new Tween(initialSeed, initialSeed, 1.4f, Easing.EaseInOut);
        _cloudOpacityTween = new Tween(new Vector3(1.0f, 0.0f, 0.0f), new Vector3(1.0f, 0.0f, 0.0f), 0.7f, Easing.EaseInOut);

        _planetObj = AddObject("planeta", sphere, _planetMaterial);
        _planetObj.Transform.Rotation = new Vector3(15.0f, 0.0f, -12.0f); // ușoară înclinare a axei
        _planetObj.Spin = new Vector3(0.0f, 10.0f, 0.0f);                  // rotație lentă în timp (respectă P, [, ])
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        // Tasta G generează o nouă sămânță 3D -> continentele se transformă lin
        if (input.WasPressed(NewPlanetAction))
        {
            _planetNumber++;
            Vector3 nextSeed = new(
                _random.NextSingle() * 40.0f - 20.0f,
                _random.NextSingle() * 40.0f - 20.0f,
                _random.NextSingle() * 40.0f - 20.0f
            );
            _seedTween.GoTo(nextSeed, 1.4f);
            ConsolePanel.PrintMessage($"planeta #{_planetNumber}: sămânță nouă");
        }

        // Tasta Space ascunde / arată norii lin
        if (input.WasPressed(ToggleCloudsAction))
        {
            _cloudsVisible = !_cloudsVisible;
            float targetOpacity = _cloudsVisible ? 1.0f : 0.0f;
            _cloudOpacityTween.GoTo(new Vector3(targetOpacity, 0.0f, 0.0f), 0.7f);
            ConsolePanel.PrintMessage(_cloudsVisible ? "nori: afișați" : "nori: ascunși");
        }

        _seedTween.Update(dt);
        _cloudOpacityTween.Update(dt);

        _planetMaterial.Uniforms.Set("uSeed", _seedTween.Value);
        _planetMaterial.Uniforms.Set("uCloudOpacity", _cloudOpacityTween.Value.X);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Planeta curentă: #{_planetNumber}   nori: {(_cloudsVisible ? "vizibili" : "ascunși")}";
        yield return $"Sămânță (uSeed): ({_seedTween.Value.X:F2}, {_seedTween.Value.Y:F2}, {_seedTween.Value.Z:F2})";
    }
}