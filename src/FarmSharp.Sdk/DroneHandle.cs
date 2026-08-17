namespace FarmSharp.Sdk;

/// <summary>
/// A reference to a drone you started with <see cref="Farm.Spawn(Action)"/>. Pass it to
/// <see cref="Farm.Wait(DroneHandle)"/> to block until that drone's program finishes.
/// </summary>
/// <param name="Id">The drone's number. The drone you start with is zero.</param>
public readonly record struct DroneHandle(int Id);
