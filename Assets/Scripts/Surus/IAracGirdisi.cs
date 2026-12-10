namespace KorNokta.Surus
{
    /// <summary>
    /// Bir aracı süren her kaynak (klavye, VR, otomatik pilot) bu arayüzü uygular.
    /// Değerler: Direksiyon -1 (sol) .. +1 (sağ), Gaz ve Fren 0 .. 1.
    /// </summary>
    public interface IAracGirdisi
    {
        float Direksiyon { get; }
        float Gaz { get; }
        float Fren { get; }

        /// <summary>true ise direksiyon değeri yumuşatılmadan doğrudan uygulanır (VR'da eller direksiyondayken).</summary>
        bool AnlikDireksiyon { get; }
    }
}
