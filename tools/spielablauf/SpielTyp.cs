#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Reflexion auf den Spielbildschirm mit Rückfall auf die Simulation (Netzwerkspiel,
/// Etappe 1b): Zustand und Regeln sind aus <see cref="RTSGameplayScreen"/> in
/// <see cref="GameSimulation"/> umgezogen. Wer ein statisches Mitglied beim
/// Namen sucht, findet es in beiden - erst im Bildschirm, dann in der Simulation. Die Aufrufe
/// heißen wie bei <see cref="Type"/>, damit die Gruppen nur <c>typeof(RTSGameplayScreen)</c>
/// gegen <see cref="Beide"/> tauschen.
/// </summary>
sealed class SpielTyp
{
    public static readonly SpielTyp Beide = new();
    public static readonly Type Bildschirm = typeof(RTSGameplayScreen);

    public static readonly Type Simulation = typeof(GameSimulation);

    static IEnumerable<Type> Typen() => new[] { Bildschirm, Simulation };

    static readonly FieldInfo SimFeld = Bildschirm.GetField("sim", BindingFlags.NonPublic | BindingFlags.Instance);

    /// <summary>Die Simulation hinter einem Spielbildschirm (Feld <c>sim</c>).</summary>
    public static GameSimulation SimVon(object bildschirm) => (GameSimulation)SimFeld.GetValue(bildschirm);

    public MethodInfo GetMethod(string name, BindingFlags bf)
        => Typen().Select(t => t.GetMethod(name, bf)).FirstOrDefault(m => m != null);

    public MethodInfo GetMethod(string name, BindingFlags bf, Type[] parameter)
        => Typen().Select(t => t.GetMethod(name, bf, parameter)).FirstOrDefault(m => m != null);

    public MethodInfo[] GetMethods(BindingFlags bf) => Typen().SelectMany(t => t.GetMethods(bf)).ToArray();

    public FieldInfo GetField(string name, BindingFlags bf)
        => Typen().Select(t => t.GetField(name, bf)).FirstOrDefault(f => f != null);

    public PropertyInfo GetProperty(string name, BindingFlags bf)
        => Typen().Select(t => t.GetProperty(name, bf)).FirstOrDefault(p => p != null);

    public Type GetNestedType(string name, BindingFlags bf)
        => Typen().Select(t => t.GetNestedType(name, bf)).FirstOrDefault(n => n != null);

    /// <summary>
    /// Ein Instanz-Mitglied (Feld oder Eigenschaft) beim Namen: erst im Bildschirm, dann in
    /// seiner Simulation. Rückgabe: das Objekt, an dem es hängt, und das Mitglied.
    /// </summary>
    public static (object Ziel, MemberInfo Mitglied) Instanz(object bildschirm, string name)
    {
        const BindingFlags alle = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
        // Reihenfolge: wie bisher die Felder des Bildschirms, dann seine Eigenschaften (auch die
        // Weiterleitungen auf die Simulation), zuletzt die Simulation selbst
        if (Bildschirm.GetField(name, alle) is { } bf)
            return (bildschirm, bf);
        if (Bildschirm.GetProperty(name, alle) is { } bp)
            return (bildschirm, bp);
        if (SimVon(bildschirm) is { } sim)
        {
            if (sim.GetType().GetField(name, alle) is { } sf)
                return (sim, sf);
            if (sim.GetType().GetProperty(name, alle) is { } sp)
                return (sim, sp);
        }
        throw new InvalidOperationException($"Feld RTSGameplayScreen.{name} (auch nicht in GameSimulation) nicht gefunden - umbenannt?");
    }

    public static object Lies(object bildschirm, string name)
        => Instanz(bildschirm, name) switch
        {
            (var z, FieldInfo f) => f.GetValue(z),
            (var z, PropertyInfo p) => p.GetValue(z),
            _ => throw new InvalidOperationException(name),
        };

    public static void Schreib(object bildschirm, string name, object wert)
    {
        var ort = Instanz(bildschirm, name);
        // Nur lesbar durchgereicht (etwa die Spielzeit): an der Simulation selbst setzen
        if (ort.Mitglied is PropertyInfo { CanWrite: false }
            && Simulation.GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance) is { } feld)
            ort = (SimVon(bildschirm), feld);
        switch (ort)
        {
            case (var z, FieldInfo f): f.SetValue(z, wert); break;
            case (var z, PropertyInfo p): p.SetValue(z, wert); break;
        }
    }

    /// <summary>
    /// Sucht eine Methode nach Name und Argumentanzahl: wie bisher die nicht öffentlichen
    /// Instanzmethoden des Bildschirms, dann die Simulation, zuletzt alles übrige des
    /// Bildschirms (öffentlich, statisch). Rückgabe: Aufrufziel (null bei statischen) und
    /// Methode, oder null.
    /// </summary>
    public static (object Ziel, MethodInfo Methode)? Finde(object bildschirm, string name, int argumente)
    {
        const BindingFlags alle = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
        var sim = SimVon(bildschirm);
        foreach (var (ziel, flags) in new[] { (bildschirm, BindingFlags.NonPublic | BindingFlags.Instance), (sim, alle), (bildschirm, alle) })
        {
            if (ziel is null)
                continue;
            var m = ziel.GetType().GetMethods(flags)
                .FirstOrDefault(x => x.Name == name && x.GetParameters().Length == argumente);
            if (m != null)
                return (m.IsStatic ? null : ziel, m);
        }
        return null;
    }

    /// <summary>Ruft eine Methode nach Name und Argumentanzahl (siehe <see cref="Finde"/>).</summary>
    public static object Rufe(object bildschirm, string name, object[] args)
        => Finde(bildschirm, name, args.Length) is { } t
            ? t.Methode.Invoke(t.Ziel, args)
            : throw new InvalidOperationException(
                $"Methode RTSGameplayScreen.{name}({args.Length} Argumente) (auch nicht in GameSimulation) nicht gefunden - umbenannt?");
}
