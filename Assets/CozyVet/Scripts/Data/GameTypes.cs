namespace CozyVet
{
    /// <summary>Muayene tepsisindeki 4 araç. Sırasını değiştirme: kayıt dosyası bu numaraları kullanır.</summary>
    public enum ToolType { Cimbiz, AtesOlcer, Tarak, Rontgen }

    public enum Species { Kedi, Kopek, Kus, Tavsan }

    /// <summary>Hasta çiftinin (sahip + hayvan) durum makinesi.</summary>
    public enum PatientState
    {
        Entering,         // Kapıdan giriyor
        WalkingToSeat,    // NavMesh ile boş koltuğa yürüyor
        Seated,           // Koltukta sırasını bekliyor
        WalkingToExam,    // Muayene kapısına yürüyor
        InExam,           // Muayene odasında (lobide görünmez)
        PayingAtCounter,  // Bankoya yürüyüp Pati Puanı veriyor
        WaitingForTreat,  // Ödül kurabiyesini bekliyor
        Exiting           // Çıkış kapısına yürüyor
    }

    /// <summary>Muayene odasındaki tedavinin durumu.</summary>
    public enum TreatmentState { Waiting, Applying, Wrong, Done }
}
