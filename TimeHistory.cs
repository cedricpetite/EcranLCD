namespace EcranLCD;

// Anneau d'horodatages ne conservant que les 60 dernières secondes,
// quel que soit l'intervalle d'échantillonnage.
internal sealed class TimeHistory
{
    public const int Capacity = 720; // 60 s au pas minimal de 100 ms, avec marge
    private const long WindowMs = 60_000;

    private readonly long[] _stamps = new long[Capacity];
    private int _head;
    private int _count;

    public int Count => _count;

    // Écrit l'horodatage et renvoie l'index où placer les valeurs associées.
    public int Add(long timestamp)
    {
        int index = _head;
        _stamps[index] = timestamp;
        _head = (_head + 1) % Capacity;
        if (_count < Capacity)
            _count++;

        long limit = timestamp - WindowMs;
        while (_count > 1)
        {
            int oldest = Index(0);
            if (_stamps[oldest] >= limit)
                break;
            _count--;
        }

        return index;
    }

    // index 0 = le plus ancien échantillon conservé.
    public int Index(int index)
    {
        int start = ((_head - _count) % Capacity + Capacity) % Capacity;
        return (start + index) % Capacity;
    }

    // Vide l'historique (nouveau jeu, nouvelle mesure…).
    public void Clear()
    {
        _head = 0;
        _count = 0;
    }
}
