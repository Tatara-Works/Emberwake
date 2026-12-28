namespace Emberwake
{
public sealed partial class EntryDisplay
{
    float refraction = 1;
    bool flipBow,bowAfterAlpha;
    void BindBow(Profile p, bool restore)
    {
        p.Bind("BowRefraction",ref refraction,0,24,restore);
        p.Bind("BowFlipY",ref flipBow,restore);
        p.Bind("BowAfterAlpha",ref bowAfterAlpha,restore);
    }
    bool BowControl()
    {
        if (tunePage != 6) return false;
        Txt(200,495,111,30,"Refraction",muted);
        refraction=Rail(317,497,123,refraction,0,24);
        Txt(449,495,60,30,refraction<=0 ? "Off" : refraction.ToString("0.#")+"×",text,bold);
        if (Btn(510,495,86,30,"Flip Y",flipBow)) flipBow=!flipBow;
        return true;
    }
}
}
