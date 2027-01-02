// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Windows.Threading;

// 0x020D is not the BLE bit field. Match in-case bits 0/1 to closed
// bits 4/5. Wear bits 2/3 can change while the other bud is in the box.
sealed class LidEvidence
{
    public int Epoch { get; private set; }
    public int Side { get; private set; }

    double first = -1, deadline;
    public void Reset()
    {
        Epoch++;
        if (Epoch == 0)
            Epoch++;
        Side = 0;
        first = -1;
    }

    public void Start(int side, double now)
    {
        Reset();
        Side = side;
        deadline = now + 5000;
    }

    public bool Active(double now)
    {
        return (Side == 1 || Side == 2) && now < deadline;
    }

    public bool Accept(int epoch, int value, double now)
    {
        if (epoch != Epoch || !Active(now))
            return false;
        if (value < 0 || value > 63 || (value & 3) != Side || ((value >> 4) & 3) != Side)
        {
            first = -1;
            return false;
        }

        if (first < 0 || now - first > 800)
        {
            first = now;
            return false;
        }

        return now - first >= 120;
    }
}

partial class Desk
{
    int reconnectTicks;
    internal void QueryLid(int epoch)
    {
        if (epoch == 0 || wire.live)
        {
            reconnectTicks = 0;
            wire.RequestLid(epoch);
        }
        // Wake the normal reconnect loop; it still enforces the user's auto/retry
        // policy and requires an existing Windows Bluetooth connection.
        else if (!settingTest && reconnectTicks++ % 3 == 0)
            wire.Wake();
    }
}

partial class VivoPopup
{
    int radioTail = -1, expiredSide;
    double tailDeadline, returnDeadline;
    bool FilterLidPacket(int bits, double now, double gap)
    {
        // An old BLE burst can outlast a control-channel closure.
        if (bits == radioTail && now < tailDeadline && gap < 800)
        {
            last = now;
            return true;
        }

        radioTail = -1;
        if ((bits & 4) != 0 || bits == 0)
        {
            expiredSide = 0;
            returnDeadline = 0;
        }

        if (expiredSide != 0 && bits == expiredSide && gap >= 5000 && !shown)
        {
            returnDeadline = now + 2500;
            candidate = -1;
            confirmed = 0;
        }

        // Silence alone never reopens the card. Require a confirmed return
        // of the other bud in the resumed burst after a single-bud timeout.
        if (expiredSide != 0 && stable == expiredSide && !shown && now < returnDeadline && bits == 3)
            resumeBurst = true;
        if (returnDeadline > 0 && now >= returnDeadline)
        {
            expiredSide = 0;
            returnDeadline = 0;
        }

        return false;
    }

    void BeginIdleFade()
    {
        expiredSide = stable == 1 || stable == 2 ? stable : 0;
        returnDeadline = 0;
        CancelProbe();
    }

    readonly LidEvidence probe = new LidEvidence();
    readonly DispatcherTimer probeTimer = new DispatcherTimer
    {
        Interval = TimeSpan.FromMilliseconds(270)
    };
    internal void ControlLink(bool online)
    {
        if (probe.Side == 0)
            return;
        if (online)
            PollCase();
        else
            ReceiveLid(probe.Epoch, -1);
    }

    void CancelProbe()
    {
        if (probe.Side == 0)
            return;
        probe.Reset();
        probeTimer.Stop();
        if (MainDesk != null)
            MainDesk.QueryLid(0);
    }

    bool CanProbe(double now)
    {
        return Enabled && shown && !closing && !stage.demo && !replay && previewAt < 0 && MainDesk != null && (stable & 4) == 0 && !session.Expired(now);
    }

    void WatchSide(int bits, double t, bool committed)
    {
        int side = bits & 3;
        if (!CanProbe(t) || side == 0 || side == 3 || (committed && (bits & 4) != 0))
        {
            CancelProbe();
            return;
        }

        if (probe.Side == side && !committed)
            return;
        CancelProbe();
        probe.Start(side, t);
        probeTimer.Start();
        PollCase();
    }

    void PollCase()
    {
        double t = clock.Elapsed.TotalMilliseconds;
        if (!CanProbe(t) || !probe.Active(t))
        {
            CancelProbe();
            return;
        }

        MainDesk.QueryLid(probe.Epoch);
    }

    internal void ReceiveLid(int epoch, int value)
    {
        double t = clock.Elapsed.TotalMilliseconds;
        if (epoch != probe.Epoch || !CanProbe(t) || !probe.Active(t))
            return;
        int side = probe.Side;
        if ((candidate & 3) != side)
            return;
        if (!probe.Accept(epoch, value, t))
            return;
        // Do not invent BLE power data or reset the five-second movement timer.
        CancelProbe();
        CancelMove();
        radioTail = side;
        tailDeadline = t + 1400;
        stable = side | 4;
        candidate = stable;
        candidateTime = t;
        confirmed = 2;
        closeHint = openingHint = resumeBurst = false;
        session.Update(stable, t);
        Animate(stable, t);
    }
}
