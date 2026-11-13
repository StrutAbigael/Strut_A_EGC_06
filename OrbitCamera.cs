using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Camera orbită: privește mereu spre un punct țintă (Target) și se mișcă
/// pe o sferă în jurul lui, definită prin distanță (rază), azimut și elevație.
/// </summary>
public class OrbitCamera : Camera
{
    // --- Starea camerei (Cerința 1) ---------------------------------------------

    public Vector3 Target { get; set; }
    public float Distance { get; private set; }
    public float Azimuth { get; private set; }     // în grade (în jurul axei Y)
    public float Elevation { get; private set; }   // în grade (deasupra planului orizontal)

    // --- Parametri (Cerința 2) ----------------------------------------------------

    public const float MaxElevation = 89.0f;
    public float MinDistance = 1.5f;
    public float MaxDistance = 40.0f;

    public float MouseSensitivity = 0.25f;   // grade pe pixel la clic stânga
    public float KeyRotateSpeed = 75.0f;     // grade pe secundă din săgeți
    public float ZoomStep = 1.0f;            // unități de distanță pe pas de rotiță

    // Valori inițiale pentru Reset()
    private static readonly Vector3 StartTarget = new(0.0f, 1.0f, -2.0f);
    private const float StartDistance = 8.0f;
    private const float StartAzimuth = 90.0f;
    private const float StartElevation = 20.0f;

    public float PanSpeed = 4.0f;            // unități pe secundă pentru mutarea țintei cu W A S D
    public float SprintFactor = 2.5f;        // cu Shift stânga

    public OrbitCamera()
    {
        Reset();
    }

    // --- Membrii abstracți din clasa Camera -------------------------------------

    public override string Name => "Orbită";

    /// <summary>
    /// Poziția = țintă + distanță · (cos el · cos az, sin el, cos el · sin az)
    /// </summary>
    public override Vector3 Position
    {
        get
        {
            float elRad = MathHelper.DegreesToRadians(Elevation);
            float azRad = MathHelper.DegreesToRadians(Azimuth);

            Vector3 directionFromTarget = new(
                MathF.Cos(elRad) * MathF.Cos(azRad),
                MathF.Sin(elRad),
                MathF.Cos(elRad) * MathF.Sin(azRad)
            );

            return Target + Distance * directionFromTarget;
        }
    }

    /// <summary>Camera privește mereu din Position spre Target.</summary>
    public override Vector3 Front => Vector3.Normalize(Target - Position);

    /// <summary>Matricea view: LookAt(poziție, țintă, (0, 1, 0)).</summary>
    public override Matrix4 ViewMatrix =>
        Matrix4.LookAt(Position, Target, Vector3.UnitY);

    public override void Update(KeyboardState keyboard, MouseState mouse, Vector2 mouseDelta, float dt)
    {
        if (mouse.IsButtonDown(MouseButton.Left))
        {
            Azimuth += mouseDelta.X * MouseSensitivity;
            Elevation += mouseDelta.Y * MouseSensitivity;
        }

        // 2. Săgețile rotesc camera de la tastatură (independent de FPS, înmulțit cu dt)
        if (keyboard.IsKeyDown(Keys.Left)) Azimuth -= KeyRotateSpeed * dt;
        if (keyboard.IsKeyDown(Keys.Right)) Azimuth += KeyRotateSpeed * dt;
        if (keyboard.IsKeyDown(Keys.Up)) Elevation += KeyRotateSpeed * dt;
        if (keyboard.IsKeyDown(Keys.Down)) Elevation -= KeyRotateSpeed * dt;

        // 3. Limităm elevația la [-89°, +89°] (evităm blocajul la poli, ca la pitch)
        Elevation = Math.Clamp(Elevation, -MaxElevation, MaxElevation);

        // 4. Rotița mouse-ului schimbă distanța (nu FOV-ul), între MinDistance și MaxDistance
        if (mouse.ScrollDelta.Y != 0.0f)
        {
            Distance = Math.Clamp(Distance - mouse.ScrollDelta.Y * ZoomStep, MinDistance, MaxDistance);
        }

        // 5. Bonus 2: W A S D mută ținta (Target) în planul orizontal XZ
        Vector3 flatForward = new(Front.X, 0.0f, Front.Z);
        if (flatForward.LengthSquared > 0.0f)
            flatForward = Vector3.Normalize(flatForward);
        else
            flatForward = -Vector3.UnitZ;

        Vector3 flatRight = Vector3.Normalize(Vector3.Cross(flatForward, Vector3.UnitY));

        Vector3 moveTarget = Vector3.Zero;
        if (keyboard.IsKeyDown(Keys.W)) moveTarget += flatForward;
        if (keyboard.IsKeyDown(Keys.S)) moveTarget -= flatForward;
        if (keyboard.IsKeyDown(Keys.D)) moveTarget += flatRight;
        if (keyboard.IsKeyDown(Keys.A)) moveTarget -= flatRight;

        if (moveTarget.LengthSquared > 0.0f)
        {
            moveTarget = Vector3.Normalize(moveTarget);
            float speed = keyboard.IsKeyDown(Keys.LeftShift) ? PanSpeed * SprintFactor : PanSpeed;
            Target += moveTarget * speed * dt;
        }
    }

    public override void Reset()
    {
        Target = StartTarget;
        Distance = StartDistance;
        Azimuth = StartAzimuth;
        Elevation = StartElevation;
        FieldOfView = 60.0f;
    }

    public override IEnumerable<string> Describe()
    {
        Vector3 pos = Position;
        yield return $"Țintă (Target) : ({Target.X,6:F2}, {Target.Y,6:F2}, {Target.Z,6:F2})";
        yield return $"Distanță (R)   : {Distance,6:F2}";
        yield return $"Azimut / Elev. : {NormalizeAngle(Azimuth),7:F1}° / {Elevation,6:F1}°";
        yield return $"Poziție        : ({pos.X,6:F2}, {pos.Y,6:F2}, {pos.Z,6:F2})";
    }

    /// <summary>Aduce un unghi în intervalul (-180°, 180°] (doar pentru afișare).</summary>
    private static float NormalizeAngle(float degrees)
    {
        degrees %= 360.0f;
        if (degrees > 180.0f) degrees -= 360.0f;
        if (degrees <= -180.0f) degrees += 360.0f;
        return degrees;
    }
}