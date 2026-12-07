namespace GGW.game._00.Codes
{
    /// <summary>은신처 등에 숨어 있으면 CCTV·경찰 시야에 감지되지 않는 대상.</summary>
    public interface IHideable
    {
        bool IsHidden { get; }
    }
}
