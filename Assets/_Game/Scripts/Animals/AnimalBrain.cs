using System.Collections.Generic;
using LucDiaMoi.Audio;
using LucDiaMoi.Building;
using LucDiaMoi.Combat;
using LucDiaMoi.Player;
using LucDiaMoi.World;
using UnityEngine;

namespace LucDiaMoi.Animals
{
    /// <summary>
    /// Bộ não của con thú, viết theo kiểu máy trạng thái: lúc nào nó cũng ở đúng một trạng thái,
    /// và mỗi trạng thái chỉ biết vài đường để chuyển sang trạng thái khác. Chỉ chạy trên máy chủ.
    /// <code>
    /// Roam (loanh quanh) ──thấy mồi──> Hunt (đuổi) ──đủ gần──> Windup (lấy đà) ──> Strike (lao tới) ──> Recover (nghỉ) ──> Hunt
    ///        └──sợ──> Flee (chạy) ──> Buried (vùi dưới cát, chỉ thằn lằn)      trúng đòn ──> Stunned (khựng) ──> Hunt
    ///                                Hunt ──trùm──> Casting (ra chiêu, xem GiantAttacks) ──> Recover
    /// </code>
    /// </summary>
    public sealed class AnimalBrain : MonoBehaviour
    {
        enum State { Roam, Flee, Hunt, Windup, Strike, Recover, Stunned, Buried, Casting }

        const float ThinkSeconds = .15f;
        const float SleepDistance = 40f;   // không ai ở gần thì ngủ cho nhẹ máy
        const float AngrySeconds = 12f;
        const float SteadySeconds = 1.8f;  // vừa khựng xong thì chừng này giây nữa mới khựng lại được, để không bị đánh dồn mãi
        const float DetourSeconds = 2.5f;  // bị tường chắn thì thử tìm đường vòng chừng này giây rồi mới cào phá
        const float FleeSeconds = 1.4f;    // chạy chừng này rồi mới kịp vùi mình xuống cát
        const float BuriedSeconds = 5f;
        const float PatienceSeconds = 30f; // đuổi mãi không đánh được thì chán

        [SerializeField] Animal animal;
        [SerializeField] AnimalMotor motor;
        [Tooltip("Chiêu riêng của trùm. Con thường thì để trống.")]
        [SerializeField] GiantAttacks special;

        readonly HashSet<GamePlayer> struck = new HashSet<GamePlayer>();
        State state;
        GamePlayer target;
        Vector2 roamGoal, lunge;
        float stateEnds, nextThink, restUntil, angryUntil, boredAt, calmUntil, steadyUntil, fledAt;
        float side = 1f;
        float blockedSince = -1;
        Structure obstacle;

        AnimalData Data => animal.Data;
        Vector2 Position => transform.position;
        bool Angry => Time.time < angryUntil;

        public Pack Pack { get; private set; }
        /// <summary>Nơi nó quanh quẩn lúc rảnh. Với gấu thì đây là hang.</summary>
        public Vector2 Home { get; set; }
        public bool IsAttacking => state == State.Windup || state == State.Strike;
        public bool IsHunting => target != null;

        public void Join(Pack pack, Vector2 home)
        {
            Pack = pack;
            pack.Members.Add(this);
            Home = roamGoal = home;
            side = Random.value < .5f ? -1f : 1f;
            nextThink = Time.time + Random.value;
        }

        void OnDestroy() => Pack?.Members.Remove(this);

        void Update()
        {
            if (!animal.IsSpawned || animal.Dead || Pack == null) return;

            switch (state)
            {
                case State.Windup:
                    if (Time.time >= stateEnds) BeginStrike();
                    return;
                case State.Strike:
                    if (special == null) HitWhoeverIsClose();
                    if (Time.time >= stateEnds) Enter(State.Recover, Data.recoverSeconds, Pose.Idle);
                    return;
                case State.Casting:
                    if (Time.time >= stateEnds) Enter(State.Recover, Data.recoverSeconds, Pose.Strike);
                    return;
                case State.Stunned:
                case State.Recover:
                case State.Buried:
                    if (Time.time < stateEnds) return;
                    state = target != null ? State.Hunt : State.Roam;
                    break;
            }

            if (Time.time < nextThink) return;
            nextThink = Time.time + ThinkSeconds;
            Think();
        }

        void Enter(State next, float seconds, Pose pose)
        {
            state = next;
            stateEnds = Time.time + seconds;
            motor.Stop();
            animal.Pose = pose;
        }

        // ------------------------------------------------- chọn việc

        void Think()
        {
            var nearest = NearestPlayer(out float distance);
            if (distance > SleepDistance)
            {
                target = null;
                state = State.Roam;
                Rest();
                nextThink = Time.time + 1f;
                return;
            }

            motor.IgnoresFire = Angry;
            if (target != null && !WorthChasing(target)) LoseInterest();
            if (target == null) Notice(nearest, distance);
            if (state == State.Recover || state == State.Buried) return; // vừa trồi lên khỏi cát, hoặc vừa vùi mình xuống

            if (target != null) Hunt();
            else if (state == State.Flee) Flee(nearest);
            else Roam();
        }

        GamePlayer NearestPlayer(out float distance)
        {
            GamePlayer best = null;
            distance = float.MaxValue;
            foreach (var player in GamePlayer.All)
            {
                if (!player.Stats.Alive) continue;
                float d = Vector2.Distance(player.transform.position, Position);
                if (d >= distance) continue;
                distance = d;
                best = player;
            }
            return best;
        }

        /// <summary>Thấy người ở gần thì phản ứng theo tính nết.</summary>
        void Notice(GamePlayer player, float distance)
        {
            if (Data.temperament == Temperament.Timid)
            {
                if (distance < Data.senseRadius && state != State.Flee) StartFleeing();
                else if (state == State.Flee && Data.burrows && distance > Data.senseRadius * 1.6f) Bury();
                else if (state == State.Flee && distance > Data.senseRadius * 2.5f && !Angry) state = State.Roam;
                return;
            }
            if (Time.time < calmUntil) return;

            // Đồng đội trong đàn thấy mồi thì cả đàn cùng đuổi.
            if (Pack.Prey != null && WorthChasing(Pack.Prey)) Chase(Pack.Prey);
            else if (distance <= Data.senseRadius && WantsToHunt(player)) Chase(player);
        }

        bool WantsToHunt(GamePlayer player) => Data.temperament switch
        {
            Temperament.PackHunter => DayNight.Current.IsNight,
            Temperament.Territorial or Temperament.Burrower => true,
            Temperament.Ambusher => InReachOfWater(player),
            Temperament.SeaHunter => InDeepWater(player),
            _ => false // con hiền chỉ đánh lại khi bị đánh, xem OnHit
        };

        bool WorthChasing(GamePlayer player)
        {
            if (player == null || !player.IsSpawned || !player.Stats.Alive) return false;
            Vector2 spot = player.transform.position;
            if (Vector2.Distance(spot, Position) > Data.giveUpDistance) return false;
            switch (Data.temperament)
            {
                case Temperament.PackHunter: return Angry || DayNight.Current.IsNight;
                case Temperament.Territorial:
                case Temperament.Burrower: return Vector2.Distance(spot, Home) <= Data.giveUpDistance;
                case Temperament.Ambusher: return InReachOfWater(player);
                case Temperament.SeaHunter: return InDeepWater(player);
                default: return Angry;
            }
        }

        /// <summary>Đang ở dưới nước hoặc đứng trên bãi cát sát mép nước.</summary>
        static bool InReachOfWater(GamePlayer player) => ForestBuilder.Current.GroundAt(player.transform.position) <= Ground.Sand;

        /// <summary>Đang bơi, lặn hoặc ngồi thuyền ở nước sâu. Vào tới bãi nông là thoát.</summary>
        static bool InDeepWater(GamePlayer player) => ForestBuilder.Current.GroundAt(player.transform.position) == Ground.Deep;

        void Chase(GamePlayer player)
        {
            if (target != player && Data.warning.Length > 0) player.Inventory.Say(Data.warning, Sfx.Danger);
            target = player;
            Pack.Prey = player;
            state = State.Hunt;
            boredAt = Time.time + PatienceSeconds;
            if (animal.Buried) Enter(State.Recover, .45f, Pose.Idle); // trồi lên, người chơi có nửa giây để lùi lại
        }

        void LoseInterest()
        {
            target = null;
            if (Pack.Prey != null && !WorthChasing(Pack.Prey)) Pack.Prey = null;
            state = State.Roam;
            restUntil = 0;
            roamGoal = Home;
            // Con giữ hang đuổi được người đi rồi thì hồi sức.
            if (Data.temperament == Temperament.Territorial || Data.temperament == Temperament.Burrower) animal.Heal();
        }

        /// <summary>Máy chủ thả đàn này đi săn một người.</summary>
        public void HuntDown(GamePlayer player, Vector2 from)
        {
            Home = from;
            calmUntil = 0;
            Chase(player);
        }

        // ------------------------------------------------- lúc rảnh

        void Roam()
        {
            state = State.Roam;
            if (Data.temperament == Temperament.Burrower)
            {
                // Về lại chỗ cũ rồi vùi mình xuống.
                if (Vector2.Distance(Position, Home) > .8f) Walk(Home, Data.walkSpeed);
                else Rest();
                return;
            }
            if (Vector2.Distance(Position, roamGoal) > .5f && Time.time < restUntil + 8f)
            {
                if (Time.time < restUntil) Rest();
                else Walk(roamGoal, Data.walkSpeed);
                return;
            }

            // Tới nơi, hoặc đi mãi không tới: nghỉ một lát rồi chọn chỗ khác.
            restUntil = Time.time + Random.Range(1.5f, 5f);
            for (int i = 0; i < 8; i++)
            {
                roamGoal = Home + Random.insideUnitCircle * Data.roamRadius;
                var ground = ForestBuilder.Current.GroundAt(roamGoal);
                if (ground >= Data.lowestGround && ground <= Data.highestGround) break;
            }
            Rest();
        }

        void Rest()
        {
            motor.Stop();
            animal.Pose = Data.temperament == Temperament.Ambusher || Data.temperament == Temperament.Burrower ? Pose.Hide : Pose.Idle;
        }

        void Walk(Vector2 goal, float speed)
        {
            motor.MoveTo(goal, speed);
            FaceTo(goal);
            // Con phục kích thì lặn tới gần rồi mới trồi lên.
            bool sneaks = Data.temperament == Temperament.Ambusher && (target == null || Vector2.Distance(goal, Position) > 3.4f);
            animal.Pose = sneaks ? Pose.Hide : Pose.Walk;
        }

        void FaceTo(Vector2 point)
        {
            float x = point.x - Position.x;
            if (Mathf.Abs(x) > .3f) animal.FacesLeft = x < 0;
        }

        void StartFleeing()
        {
            state = State.Flee;
            fledAt = Time.time;
        }

        void Bury() => Enter(State.Buried, BuriedSeconds, Pose.Hide);

        void Flee(GamePlayer from)
        {
            if (Data.burrows && Time.time > fledAt + FleeSeconds)
            {
                Bury();
                return;
            }
            Vector2 away = (Position - (Vector2)from.transform.position).normalized;
            if (away == Vector2.zero) away = Vector2.right;
            // Chạy hơi vòng, không phải lúc nào cũng thẳng một đường.
            away = Quaternion.Euler(0, 0, Mathf.PerlinNoise(Time.time * .8f, Home.x) * 80f - 40f) * away;
            Walk(Position + away * 4f, Data.runSpeed);
        }

        // ------------------------------------------------- đi săn

        void Hunt()
        {
            state = State.Hunt;
            Vector2 prey = target.transform.position;
            float distance = Vector2.Distance(prey, Position);

            var fire = Data.fearsFire && !Angry ? Campfire.BurningNear(prey, 5f) : null;
            if (fire != null)
            {
                boredAt = Time.time + PatienceSeconds; // con mồi còn ngồi bên lửa thì nó còn rình
                Circle(fire.transform.position, 7.5f, Data.walkSpeed * 1.8f);
                return;
            }

            if (Time.time > boredAt)
            {
                calmUntil = Time.time + 10f;
                Pack.Prey = null;
                LoseInterest();
                return;
            }

            if (special != null && special.TryBegin(distance, out float seconds))
            {
                boredAt = Time.time + PatienceSeconds;
                Enter(State.Casting, seconds, Pose.Ready);
                FaceTo(prey);
                return;
            }

            bool mayAttack = !Pack.SomeoneAttacks && Time.time >= Pack.NextAttack;
            if (IsWalledOff(prey, mayAttack)) return;
            if (distance <= Data.reach && mayAttack)
            {
                obstacle = null;
                boredAt = Time.time + PatienceSeconds;
                Enter(State.Windup, Data.windupSeconds, Pose.Ready);
                FaceTo(prey);
                if (special != null) special.WarnAround(Data.hitRadius, Data.windupSeconds); // trùm đứng yên giơ tay, ai còn ở trong vòng đỏ là trúng
                else motor.MoveTo(prey, Data.runSpeed * .6f); // vừa lấy đà vừa bám theo
            }
            else if (!mayAttack && distance < 5f) Circle(prey, 3.6f, Data.runSpeed * .8f);
            else Walk(prey, Data.runSpeed);
        }

        /// <summary>
        /// Có tường chắn giữa nó và con mồi. Lúc đầu nó tìm đường vòng, không được thì phá.
        /// Phá tường không làm nó hết chán, nên một lát sau nó vẫn bỏ đi.
        /// </summary>
        bool IsWalledOff(Vector2 prey, bool mayAttack)
        {
            obstacle = Structure.Between(Position, prey, true);
            if (obstacle == null)
            {
                blockedSince = -1;
                return false;
            }
            if (blockedSince < 0) blockedSince = Time.time;
            bool tired = Time.time > blockedSince + DetourSeconds;
            bool close = Vector2.Distance(Position, obstacle.Center) <= Data.reach;
            if (tired && close && mayAttack)
            {
                Enter(State.Windup, Data.windupSeconds, Pose.Ready);
                FaceTo(obstacle.Center);
            }
            else if (tired && close) Circle(obstacle.Center, 2f, Data.walkSpeed);
            else Walk(prey, Data.runSpeed);
            return true;
        }

        /// <summary>Đi vòng quanh một điểm: quanh con mồi khi chờ tới lượt, quanh đống lửa khi không dám vào.</summary>
        void Circle(Vector2 center, float radius, float speed)
        {
            if (Random.value < .02f) side = -side;
            var outward = (Position - center).normalized;
            if (outward == Vector2.zero) outward = Vector2.right;
            Vector2 next = center + (Vector2)(Quaternion.Euler(0, 0, 40f * side) * outward) * radius;
            motor.MoveTo(next, speed);
            FaceTo(center);
            animal.Pose = Pose.Walk;
        }

        void BeginStrike()
        {
            if (target == null || !target.Stats.Alive)
            {
                Enter(State.Recover, .3f, Pose.Idle);
                return;
            }
            Vector2 goal = obstacle != null ? obstacle.Center : (Vector2)target.transform.position;
            lunge = (goal - Position).normalized;
            if (lunge == Vector2.zero) lunge = Vector2.down;
            struck.Clear();
            Enter(State.Strike, Data.lungeSeconds, Pose.Strike);
            FaceTo(goal);
            motor.Dash(lunge, Data.lungeSpeed, Data.lungeSeconds);
            if (special != null) HitWhoeverIsClose(); // trùm chỉ đánh trúng đúng lúc vòng đỏ đầy, bước vào sau đó là an toàn
            if (obstacle != null) obstacle.TakeHit(Data.damage, lunge, null, Data.killText);
            Pack.NextAttack = stateEnds + .5f;
        }

        void HitWhoeverIsClose()
        {
            var mouth = special != null ? Position : Position + lunge * .4f; // vòng đỏ của trùm vẽ quanh chân nó
            foreach (var player in GamePlayer.All)
            {
                if (!player.Combat.CanBeHit || Vector2.Distance(player.transform.position, mouth) > Data.hitRadius) continue;
                if (Structure.Between(Position, player.transform.position, true) != null) continue; // không cắn xuyên tường được
                if (!struck.Add(player)) continue;
                bool sheltered = player.Boat.Current != null; // thuyền đỡ đòn thay
                player.Combat.TakeHit(Data.damage, lunge * 7f, null, Data.killText);
                if (sheltered) continue;
                if (Data.poisonSeconds > 0) player.Stats.Poison(Data.poisonSeconds);
                if (Data.burnSeconds > 0) player.Stats.Burn(Data.burnSeconds);
            }
        }

        // ------------------------------------------------- bị đánh

        public void OnHit(GamePlayer attacker, Vector2 push)
        {
            motor.Push(Data.heavy ? push * .25f : push);
            angryUntil = Time.time + AngrySeconds;

            if (Data.temperament == Temperament.Timid)
            {
                if (state != State.Flee) StartFleeing();
                return;
            }
            foreach (var member in Pack.Members) member.Provoke(attacker);
            // Con nhỏ bị khựng lại, hụt luôn đòn đang lấy đà. Con to thì không.
            if (Data.heavy || state == State.Strike || Time.time < steadyUntil) return;
            steadyUntil = Time.time + SteadySeconds;
            Enter(State.Stunned, .3f, Pose.Idle);
        }

        void Provoke(GamePlayer attacker)
        {
            if (attacker == null) return;
            angryUntil = Time.time + AngrySeconds;
            calmUntil = 0;
            bool resting = special != null && state == State.Recover; // trùm nghỉ sau mỗi đòn, đó là lúc cho người chơi xông vào đánh
            if (IsAttacking || resting || state == State.Stunned || state == State.Casting) target = Pack.Prey = attacker;
            else Chase(attacker);
        }
    }
}
