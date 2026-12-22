using System.Collections;
using UnityEngine;

namespace CozyVet
{
    /// <summary>
    /// LİDER AJAN: Evcil hayvan sahibi. Giriş > Koltuk > Muayene Kapısı > Banko > Çıkış
    /// rotasını NavMeshAgent ile izleyen durum makinesi.
    /// </summary>
    [RequireComponent(typeof(AgentBody))]
    public class PatientAgent : MonoBehaviour
    {
        public PatientState State { get; private set; }
        public AgentBody Body { get; private set; }
        public PetFollower Pet { get; private set; }
        public TreatmentCase Case { get; private set; }

        ClinicManager clinic;
        Seat seat;
        bool called, examFinished, treatGiven;

        void Awake() => Body = GetComponent<AgentBody>();

        public void Begin(ClinicManager manager, PetFollower pet, CharacterData owner, CharacterData animal,
                          TreatmentCase treatment, Seat reservedSeat)
        {
            clinic = manager;
            Pet = pet;
            Case = treatment;
            seat = reservedSeat;
            Body.Init(owner, clinic.entrance.position);
            Pet.Body.Init(animal, (Vector2)clinic.entrance.position + new Vector2(0.1f, -0.35f));
            State = PatientState.Entering;
            StartCoroutine(RunStateMachine());
        }

        // Dışarıdan gelen olaylar
        public void CallToExam() => called = true;
        public void FinishExam() => examFinished = true;
        public void ReceiveTreat() => treatGiven = true;

        IEnumerator RunStateMachine()
        {
            while (true)
            {
                switch (State)
                {
                    case PatientState.Entering:
                        clinic.door.Open();
                        StartCoroutine(Pet.Body.FadeTo(1f));
                        yield return Body.FadeTo(1f);
                        Pet.Follow(Body);
                        State = PatientState.WalkingToSeat;
                        break;

                    case PatientState.WalkingToSeat:
                        yield return Body.WalkTo(seat.ownerApproach.position);
                        clinic.door.Close();
                        Coroutine rest = StartCoroutine(Pet.GoRest(seat));
                        yield return Body.HopAndSit(seat.ownerSit.position);
                        yield return rest;
                        State = PatientState.Seated;
                        clinic.OnPatientSeated(this);
                        break;

                    case PatientState.Seated:
                        yield return new WaitUntil(() => called);
                        State = PatientState.WalkingToExam;
                        break;

                    case PatientState.WalkingToExam:
                        Coroutine petStand = StartCoroutine(Pet.Body.StandUp(seat.petRest.position));
                        yield return Body.StandUp(seat.ownerApproach.position);
                        yield return petStand;
                        clinic.seats.Release(seat);
                        Pet.Follow(Body);
                        yield return Body.WalkTo(clinic.examDoor.position);
                        yield return WaitForPet();
                        StartCoroutine(Pet.Body.FadeTo(0f));
                        yield return Body.FadeTo(0f);
                        State = PatientState.InExam;
                        break;

                    case PatientState.InExam:
                        clinic.BeginExam(this);
                        yield return new WaitUntil(() => examFinished);
                        State = PatientState.PayingAtCounter;
                        break;

                    case PatientState.PayingAtCounter:
                        StartCoroutine(Pet.Body.FadeTo(1f));
                        yield return Body.FadeTo(1f);
                        yield return Body.WalkTo(clinic.counter.position);
                        Pet.StopFollowing();
                        yield return Pet.Body.WalkTo(clinic.counterPet.position);
                        State = PatientState.WaitingForTreat;
                        break;

                    case PatientState.WaitingForTreat:
                        clinic.OnPatientAtCounter(this);
                        yield return new WaitUntil(() => treatGiven);
                        yield return new WaitForSeconds(1.8f);
                        clinic.OnPatientLeavingCounter(this);
                        State = PatientState.Exiting;
                        break;

                    case PatientState.Exiting:
                        Pet.Follow(Body);
                        yield return Body.WalkTo(clinic.entrance.position, 0.15f);
                        clinic.door.Open();
                        yield return WaitForPet();
                        StartCoroutine(Pet.Body.FadeTo(0f));
                        yield return Body.FadeTo(0f);
                        clinic.door.Close();
                        clinic.OnPatientLeft(this);
                        yield break;
                }
            }
        }

        IEnumerator WaitForPet()
        {
            float timeout = Time.time + 2f;
            while (Time.time < timeout && Vector2.Distance(Pet.Body.Position, Body.Position) > 1f)
                yield return null;
        }
    }
}
