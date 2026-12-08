using System.Collections.Generic;
using UnityEngine;

public abstract class TravellerNPCMachine : NPCMachine, IActionSecondaryInteract, IEncounterAnnounce
{
    private const float LeaveAfter = 90f;
    private const float LeaveDistance = 30f;
    private const float FleeFallback = 12f;

    public abstract string Announce { get; }
    protected abstract string Greeting { get; }
    protected abstract EncounterDirector.Kind EncounterKind { get; }
    protected virtual bool IsTraveller => true;

    private float _leaveAt;

    protected Sprite Portrait => Cache.LoadSprite("Sprite/" + Info.CharSprite);

    public override void OnStart()
    {
        base.OnStart();
        if (!IsTraveller) return;

        _leaveAt = Time.time + LeaveAfter;
        AddState(new MobFleeDespawn(LeaveDistance));
    }

    public override void OnUpdate()
    {
        if (!IsTraveller)
        {
            base.OnUpdate();
            return;
        }

        if (IsInteracting)
        {
            _leaveAt = Time.time + LeaveAfter;
            return;
        }

        if (IsCurrentState<MobHit>() || IsCurrentState<MobAttackSwing>()) return;

        if (IsCurrentState<MobFleeDespawn>())
        {
            if (Time.time >= _leaveAt) Depart();
            return;
        }

        if (UpdateThreat()) return;

        PlayerInfo player = Main.PlayerInfo;
        if (player == null || player.Destroyed)
        {
            Depart();
            return;
        }

        bool playerGone = Helper.SquaredDistance(player.position, transform.position) >
                          LeaveDistance * LeaveDistance;
        if (playerGone || Time.time >= _leaveAt)
        {
            WalkAway(player);
            return;
        }

        if (!IsCurrentState<DefaultState>()) return;
        SetState<MobIdle>();
    }

    public virtual void OnActionSecondary(Info info)
    {
        BeginInteraction();
        ShowMenu(info as PlayerInfo ?? Main.PlayerInfo);
    }

    protected abstract void ShowMenu(PlayerInfo payer);

    protected void ShowRoot(Dictionary<string, Dialogue> options)
    {
        ShowDialogue(new Dialogue { Text = Greeting, Sprite = Portrait, Next = options });
    }

    protected Dialogue Line(string text) => new Dialogue { Text = text, Sprite = Portrait };

    private void WalkAway(PlayerInfo player)
    {
        _leaveAt = Time.time + FleeFallback;
        Info.SpeedGround = 6f;
        Info.Target = player;
        Info.PathingStatus = PathingStatus.Pending;
        SetState<MobFleeDespawn>();
    }

    protected virtual void Depart()
    {
        if (IsTraveller) EncounterDirector.MarkLeft(EncounterKind);
        Info.Destroy();
        Unload();
    }
}
