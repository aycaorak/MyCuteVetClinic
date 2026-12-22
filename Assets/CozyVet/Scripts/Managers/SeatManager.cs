using System.Collections.Generic;
using UnityEngine;

namespace CozyVet
{
    /// <summary>Koltukların boş/dolu durumunu tutar ve yeni gelen hastaya hedef koltuk atar.</summary>
    public class SeatManager : MonoBehaviour
    {
        public List<Seat> seats = new List<Seat>();

        public bool HasFreeSeat => seats.Exists(s => !s.Occupied);

        public bool TryReserve(out Seat seat)
        {
            List<Seat> free = seats.FindAll(s => !s.Occupied);
            seat = free.Count > 0 ? free[Random.Range(0, free.Count)] : null;
            if (seat == null) return false;
            seat.Occupied = true;
            return true;
        }

        public void Release(Seat seat) => seat.Occupied = false;

        public void ReleaseAll() => seats.ForEach(s => s.Occupied = false);

        /// <summary>Dekor dükkânından alınan yeni koltuğu sisteme ekler.</summary>
        public void Register(Seat seat) => seats.Add(seat);
    }
}
