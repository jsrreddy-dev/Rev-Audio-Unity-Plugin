# Connect your car script

Set the values every frame, in `Update` or `FixedUpdate`. Values out of range are limited, and bad numbers (NaN) can't break the sound.

If your car has a Rigidbody, set its **Interpolate** to *Interpolate*. Otherwise it moves in small jumps, which makes the pass-by effect less smooth.

## You only know the speed

**RPM Source: Estimate from speed.** Gears change by themselves. Set **Top Speed** on the component.

```csharp
engine.Speed = body.linearVelocity.magnitude; // metres per second
engine.Throttle = throttle;                   // 0 to 1
```

## Your car works out its own RPM

**RPM Source: From my game.**

```csharp
engine.Rpm = car.rpm;
engine.Throttle = car.throttle;
engine.Speed = car.speed;

if (car.shiftedUp) engine.ShiftUp();     // the crack and the cut
if (car.shiftedDown) engine.ShiftDown(); // the blip
```

Use the real RPM of the car sound: if the car sound idles at 5000 (F1) and your car idles at 900, the engine sounds switched off. Change **Idle Rpm** and **Redline** in a copy of the car sound to match your car.

In this mode your game owns the RPM. `ShiftUp()` and `ShiftDown()` only make the sound of a gear change, so your RPM should drop or rise by itself.

## Wheel Colliders

**RPM Source: From my game.**

```csharp
using RevAudio;
using UnityEngine;

public class WheelColliderCar : MonoBehaviour
{
    public RevEngine engine;
    public Rigidbody body;
    public WheelCollider drivenLeft, drivenRight;
    public float[] ratios = { 3.1f, 2.3f, 1.8f, 1.45f, 1.2f, 1 };
    public float finalDrive = 3.5f;

    int gear;

    // Call this from your own controls script.
    public void Drive(float throttle)
    {
        RevCarSound car = engine.Sound;
        float wheelRpm = Mathf.Abs(drivenLeft.rpm + drivenRight.rpm) / 2;
        float rpm = Mathf.Max(wheelRpm * ratios[gear] * finalDrive, car.idleRpm);

        if (rpm > car.redline * 0.97f && gear < ratios.Length - 1) { gear++; engine.ShiftUp(); }
        else if (rpm < car.redline * 0.45f && gear > 0) { gear--; engine.ShiftDown(); }

        engine.Rpm = rpm;
        engine.Throttle = throttle;
        engine.Speed = body.linearVelocity.magnitude;
    }
}
```

## Cars without a Rigidbody, such as AI on a path

**RPM Source: Estimate from speed.**

```csharp
Vector3 last;
float speed, acceleration;

void Start() => last = transform.position;

void Update()
{
    if (Time.deltaTime <= 0) return;
    float measured = Vector3.Distance(transform.position, last) / Time.deltaTime;
    speed = Mathf.SmoothDamp(speed, measured, ref acceleration, 0.3f); // evens out small jumps
    engine.Speed = speed;
    engine.Throttle = acceleration > -2 ? 1 : 0; // off the throttle when clearly slowing down
    last = transform.position;
}
```

## Garage or menu

**RPM Source: Rev from throttle**, and under **Advanced**, **Placement: Always close**.

```csharp
engine.Throttle = revButtonHeld ? 1 : 0;
```

`ShiftUp()` and `ShiftDown()` work here too.

## Cockpit and chase cameras

```csharp
engine.Placement = cockpit ? RevPlacement.AlwaysClose : RevPlacement.InTheWorld;
engine.Distance = cockpit ? 0.1f : 0.35f;
```

## Switch the engine off and on

```csharp
engine.Rpm = 0;           // From my game: the engine fades out, wind stays
engine.enabled = false;   // any mode: the whole car fades out
```

## Tunnel

```csharp
void OnTriggerEnter(Collider other)
{
    var engine = other.GetComponentInParent<RevEngine>();
    if (engine != null) engine.Echo = 1;
}

void OnTriggerExit(Collider other)
{
    var engine = other.GetComponentInParent<RevEngine>();
    if (engine != null) engine.Echo = 0.35f;
}
```

## Show the gear and RPM

```csharp
label.text = $"{engine.Rpm:0} RPM, gear {engine.Gear}";
```

With **From my game**, show your own car's gear instead. Rev Audio only counts the shifts you tell it about.
