using System;

namespace FangDesk;

internal sealed class Moments {
    public DateTime Now=DateTime.Now;
    public DateTime? Until,PausedAt,Afterglow,RestUntil;
    public int LookingMonth=0,PhotoSlot=0,Word=0,CustomFocus;
    public string Toast;
    public DateTime ToastUntil;
    public bool Focus=>Until.HasValue;
    public bool Finish=>Afterglow.HasValue && Now<Afterglow;
    public int Remaining=>Math.Max(0,(int)Math.Ceiling(((Until??Now)-(PausedAt??Now)).TotalSeconds));
    public int Breath=>Math.Max(0,(int)Math.Ceiling(((RestUntil??Now)-Now).TotalSeconds));
    public bool Tick(DateTime now) {
        Now=now;
        if(Focus && Remaining==0) {
            Until=PausedAt=null;Afterglow=now.AddSeconds(35);return true;
        }
        if(Afterglow.HasValue && !Finish){Afterglow=null;return true;}
        if(RestUntil.HasValue && Breath==0){RestUntil=null;return true;}
        if(Toast!=null && ToastUntil<Now){Toast=null;return true;}
        return false;
    }
    public void Flash(string text,int seconds=6) {Toast=text;ToastUntil=Now.AddSeconds(seconds);}
    public void Start(int minutes) {Until=Now.AddMinutes(minutes);PausedAt=null;Afterglow=null;CustomFocus=minutes;Toast=null;}
    public void Toggle() {
        if(!Focus)return;
        if(PausedAt.HasValue){Until=Until+(Now-PausedAt.Value);PausedAt=null;}else PausedAt=Now;
    }
    public void Stop() {Until=PausedAt=Afterglow=null;}
    public string Timer=>Remaining/60+":"+(Remaining%60).ToString("00");
    public double SunProgress => Focus?Math.Max(0,Math.Min(1,1-Remaining/Math.Max(1d,CustomFocus*60d))):Finish?1:0;
    // Review advances an isolated clock. Never start or seek the desktop focus session.
    internal static Moments Demonstration(DateTime origin,int minutes,double fraction) {
        var isolated=new Moments {Now=origin};
        isolated.Start(minutes);
        isolated.Tick(origin.AddSeconds(minutes*60*Math.Max(0,Math.Min(1,fraction))));
        return isolated;
    }
}
