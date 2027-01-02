using SimsBabi.Core;
using SimsBabi.Core.Online;
using UnityEngine;
using UnityEngine.UI;

namespace SimsBabi.Game
{
    /// <summary>Un joueur visible dans la rue, avec son prénom et sa bulle.</summary>
    public sealed class AvatarView : MonoBehaviour
    {
        /// <summary>Le joueur se tient à peu près là, devant la caméra.</summary>
        const float EarMeters = 7f;
        const float LowFit = 0.82f, LowRecline = 16f;
        public const float RideSeconds = 5.5f, StairSeconds = 9f;
        const float BubbleSeconds = 6f, FacingSeconds = 7f;
        const float LabelHeight = 1.95f, SeatedLabelHeight = 1.6f, SitDrop = 0.02f;
        const float CushionHeight = 0.45f, CabinHeight = 150f, RearDrop = 0.07f, RoofLabelHeight = 1.9f, RoofLabelStep = 0.42f;

        /// <summary>Couché : hauteur du dos au sol et sur le matelas du brancard, et des étiquettes au-dessus.</summary>
        const float GroundLift = 0.12f, MattressLift = 0.74f, LyingLabelHeight = 0.9f, StretcherLabelHeight = 1.55f, LaySeconds = 0.35f;
        const string StretcherModel = "brancard";

        /// <summary>Le temps d'ouvrir la portière, puis de s'asseoir.</summary>
        const float StandSeconds = 0.35f, SlideSeconds = 0.55f, BoardMeters = 7f;
        CarView lastCar;
        int lastSeat;
        float boardedAt = -10f;
        bool isPlaced;
        Groceries carried;

        ClipPlayer player;
        Shapes shapes;
        GameObject stretcher;

        /// <summary>Ce que l'on voit : la tenue de service y remplace celle du compte. Refaite quand l'une des deux change.</summary>
        PlayerLook worn;
        Uniform uniform;
        GameObject body;
        RectTransform nameTag, bubble;
        Text bubbleText;
        Color bubbleColor;
        float bubbleUntil, facesUntil, speaksUntil;
        long lastTurn;

        /// <summary>Il discute avec quelqu'un du jeu : chacun parle à son tour.</summary>
        public bool IsChatting { get; set; }

        /// <summary>Le geste à deux en cours, ou attendu tant que l'un des deux marche encore.</summary>
        const float WaitSeconds = 8f, FarMeters = 2.2f, StepSpeed = 0.9f, NearMeters = 0.02f, LeaveSpeed = 4f, StepRate = 0.8f;
        AvatarView partner;
        Gesture tender;
        bool isEmbracing;
        Duet duet;

        /// <summary>Les quelques pas faits à l'écran pour se rejoindre, puis pour revenir à sa place.</summary>
        Vector3 stray;
        bool isStepping, isClose;
        float embraceUntil;
        MapPoint facing;
        Image dish;
        GameObject voice;
        byte shownDish;
        PrisonActivity shownActivity;
        WorkTask shownTask;

        /// <summary>Sur un escalier, on marche ; sur un escalator, on se laisse porter.</summary>
        bool isClimbing, isMine;

        /// <summary>Le trajet en cours sur un escalator : d'où, vers où, et depuis quand.</summary>
        Vector3 rideFrom, rideTo;
        float rideAt = -StairSeconds;
        bool isInCabin;
        readonly StairFeet feet = new StairFeet();
        bool IsRiding => Time.time < rideAt + (isClimbing ? StairSeconds : RideSeconds);

        public RemotePlayer Player { get; private set; }

        public void Initialize(RemotePlayer remote, bool isMe, Shapes shapes, RectTransform labels)
        {
            isMine = isMe;
            body = new GameObject("Corps");
            body.transform.SetParent(transform, false);
            this.shapes = shapes;
            Wear(remote);
            player = Look.Create(worn, body.transform, shapes, uniform: uniform);

            nameTag = Ui.Rect(labels, remote.Name);
            nameTag.anchorMin = nameTag.anchorMax = Vector2.zero;
            nameTag.sizeDelta = Vector2.zero;
            RectTransform plate = AddPlate(nameTag, Protocol.FirstName(remote.Name), isMe, remote.IsNpc);

            // Une pastille à côté du prénom quand il parle de vive voix.
            Image wave = Ui.Box(nameTag, new Rect(plate.sizeDelta.x / 2f + 6f, -19f, 38f, 38f), Ui.Accent, "_rond");
            Ui.Icon(wave.transform, new Rect(7f, 7f, 24f, 24f), "micro", Ui.On(Ui.Accent));
            voice = wave.gameObject;
            voice.SetActive(false);

            dish = Ui.Picture(nameTag, new Rect(-32f, -104f, 64f, 64f), MaquisMenu.PictureOf(Dish.All[0]));
            dish.gameObject.SetActive(false);

            bubble = Ui.Anchored(nameTag, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(380f, 90f), Ui.Selected);
            bubble.anchoredPosition = new Vector2(0f, 26f);
            bubble.GetComponent<Graphic>().raycastTarget = false;
            bubbleColor = bubble.GetComponent<Graphic>().color;
            bubbleText = Ui.Label(bubble, new Rect(18f, 0f, 344f, 90f), "", Ui.Small, Ui.Ink, TextAnchor.MiddleCenter);
            bubble.gameObject.SetActive(false);
            Refresh(remote);
        }

        static readonly Color PlayerPlate = new Color(0.05f, 0.2f, 0.42f, 0.94f), NpcPlate = new Color(0.1f, 0.11f, 0.13f, 0.5f), NpcInk = new Color(1f, 1f, 1f, 0.72f);

        /// <summary>
        /// Le prénom au-dessus de la tête. Un vrai joueur : plaque bleue et point vert, comme « En ligne » dans l'écran social.
        /// Un personnage du jeu : plaque pâle, plus petite, avec « PNJ ».
        /// </summary>
        static RectTransform AddPlate(Transform parent, string name, bool isMe, bool isNpc)
        {
            const float height = 38f, pad = 16f, dot = 16f, gap = 10f;
            RectTransform plate = Ui.Anchored(parent, Vector2.one * 0.5f, Vector2.zero, new Vector2(100f, height), isMe ? Ui.Accent : isNpc ? NpcPlate : PlayerPlate);
            plate.GetComponent<Graphic>().raycastTarget = false;
            float left = pad;
            if (!isMe && !isNpc)
            {
                Ui.Box(plate, new Rect(left, (height - dot) / 2f, dot, dot), SocialScreen.DotOf(FriendState.Online), "_rond");
                left += dot + gap;
            }
            Text label = Ui.Label(plate, new Rect(left, 0f, 300f, height), name, isNpc ? 22 : Ui.Small, isMe ? Ui.Ink : isNpc ? NpcInk : Color.white);
            left += Ui.Fit(label, 300f).x;
            Ui.Place(label.rectTransform, new Rect(left - label.rectTransform.sizeDelta.x, 0f, label.rectTransform.sizeDelta.x, height));
            if (isNpc)
            {
                left += gap;
                Text mark = Ui.Label(plate, new Rect(left, 0f, 80f, height), "PNJ", 18, NpcInk);
                float wide = Ui.Fit(mark, 80f).x;
                Ui.Place(mark.rectTransform, new Rect(left, 0f, wide, height));
                left += wide;
            }
            plate.sizeDelta = new Vector2(left + pad, height);
            return plate;
        }

        /// <summary>Le serveur renvoie un nouvel objet à chaque reconnexion : l'avatar, lui, reste.</summary>
        public void Refresh(RemotePlayer remote)
        {
            PlayerLook before = worn;
            Uniform wasUniform = uniform;
            Wear(remote);
            if (wasUniform != uniform) player.Body.GetComponent<Person>().Wear(uniform, worn);
            else if (before != worn && !Outfit.IsSame(before, worn)) player.Body.GetComponent<Person>().Show(worn);
            Player = remote;
        }

        void Wear(RemotePlayer remote)
        {
            worn = remote.Look;
            uniform = Uniforms.Worn(remote);
        }

        /// <summary>Debout, ou couché sur le dos, au sol ou sur un brancard. Le corps bascule autour de son milieu, quelle que soit la taille.</summary>
        void Lay(BodyState state)
        {
            bool isLying = state == BodyState.Lying || state == BodyState.OnStretcher, hasStretcher = false;
            if (state == BodyState.OnStretcher)
            {
                // Sans le modèle, il reste couché au sol : pas de cube gris dans la rue.
                if (stretcher == null && ModelStore.IsReady(StretcherModel) && ModelStore.Model(StretcherModel) != null) stretcher = shapes.AddModel(transform, StretcherModel, Vector3.zero, 180f);
                hasStretcher = stretcher != null;
            }
            if (stretcher != null && stretcher.activeSelf != hasStretcher) stretcher.SetActive(hasStretcher);
            Vector3 place = isLying ? new Vector3(0f, hasStretcher ? MattressLift : GroundLift, -Player.Look.Height * 0.005f) : Vector3.zero;
            Quaternion turn = isLying ? Quaternion.Euler(-90f, 180f, 0f) : Quaternion.identity;
            float ease = 1f - Mathf.Exp(-Time.deltaTime / LaySeconds * 3f);
            body.transform.localPosition = Vector3.Lerp(body.transform.localPosition, place, ease);
            body.transform.localRotation = Quaternion.Slerp(body.transform.localRotation, turn, ease);
        }

        static float LabelOf(BodyState state) => state == BodyState.Lying ? LyingLabelHeight : state == BodyState.OnStretcher ? StretcherLabelHeight : LabelHeight;

        /// <param name="isAct">Une action écrite, dans une bulle d'une autre couleur que la parole.</param>
        public void Say(string text, bool isAct = false)
        {
            var back = bubble.GetComponent<Glass>();
            back.color = isAct ? RoleplayPanel.ActColor : bubbleColor;
            back.ShapeFlat(Daylight.Corner, back.color, true);
            bubbleText.text = text;
            bubble.gameObject.SetActive(true);
            Vector2 size = Ui.Fit(bubbleText, 344f);
            bubble.sizeDelta = new Vector2(Mathf.Max(90f, size.x + 36f), size.y + 28f);
            Ui.Place(bubbleText.rectTransform, new Rect((bubble.sizeDelta.x - size.x) / 2f, 14f, size.x, size.y));
            bubbleUntil = Time.unscaledTime + BubbleSeconds;
            if (!isAct) speaksUntil = Time.unscaledTime + Mathf.Clamp(0.6f + text.Length * 0.06f, 1f, BubbleSeconds);
            nameTag.SetAsLastSibling();
        }

        /// <summary>Fait un geste, tourné vers quelqu'un.</summary>
        public void Perform(Gesture gesture, Vector3 target)
        {
            player.Perform(gesture);
            Vector3 toward = target - transform.localPosition;
            facing = new MapPoint(toward.x, toward.z);
            facesUntil = Time.unscaledTime + FacingSeconds;
        }

        /// <summary>Un geste à deux : chacun attend que l'autre soit arrivé, puis ils se rejoignent en quelques pas, face à face.</summary>
        /// <param name="leads">Vrai pour celui qui l'a proposé.</param>
        public void Embrace(Gesture gesture, AvatarView other, bool leads)
        {
            partner = other;
            tender = gesture;
            isEmbracing = isClose = false;
            duet = new Duet(gesture, leads, worn, other.body.transform, other.worn);
            embraceUntil = Time.unscaledTime + WaitSeconds;
        }

        /// <summary>L'écart à l'écran pendant un geste à deux ; false quand il n'y en a pas.</summary>
        bool Join(bool isWalking, Vector3 goal, long now, out Vector3 place, out MapPoint toward)
        {
            place = goal;
            toward = default;
            if (partner == null) return false;
            bool isBusy = partner.Player.Walk.At(now, out MapPoint other, out _);
            var there = new Vector3(other.X, 0f, other.Y);
            Vector3 gap = there - goal;
            bool isLeaving = isEmbracing && (isWalking || isBusy);
            if (isLeaving) duet.IsCut = true;
            // Personne ne repart les bras encore autour de l'autre.
            bool isOver = isEmbracing && duet.IsOver && (partner.partner != this || partner.duet.IsOver);
            if (Time.unscaledTime > embraceUntil || isOver || isLeaving || !isWalking && !isBusy && gap.magnitude > FarMeters)
            {
                partner = null;
                isClose = false;
                return false;
            }
            if (isWalking || isBusy) return false;
            // Au même endroit, le rang des identifiants dit qui est de quel côté.
            Vector3 way = gap.magnitude > 0.05f ? gap.normalized : string.CompareOrdinal(Player.Id, partner.Player.Id) < 0 ? Vector3.right : Vector3.left;
            place = (goal + there) / 2f - way * (duet.Apart / 2f) + Vector3.Cross(Vector3.up, way) * duet.Aside;
            toward = new MapPoint(way.x, way.z);
            isClose = (transform.localPosition - place).magnitude < NearMeters * 2f && Vector3.Angle(transform.localRotation * Vector3.forward, way) < 8f;
            // Le geste commence quand les deux sont en place, jamais dans le vide.
            if (!isEmbracing && isClose && (partner.isClose || partner.isEmbracing))
            {
                isEmbracing = true;
                embraceUntil = Time.unscaledTime + Duet.Seconds * 2f;
                player.Perform(tender, duet);
            }
            return true;
        }

        /// <summary>Va vers sa place à deux, ou revient à la sienne, d'un pas tranquille.</summary>
        Vector3 StepTo(Vector3 wanted, bool isWalking)
        {
            Vector3 before = stray;
            stray = Vector3.MoveTowards(stray, wanted, (isWalking ? LeaveSpeed : StepSpeed) * Time.deltaTime);
            isStepping = !isWalking && (stray - wanted).magnitude > NearMeters;
            return stray - before;
        }

        public void ShowVoice(bool isTalking)
        {
            if (voice.activeSelf != isTalking) voice.SetActive(isTalking);
        }

        /// <param name="street">Rue où l'on est : elle dit où sont les chaises.</param>
        /// <param name="car">Voiture où il est assis, ou null.</param>
        /// <param name="level">Le niveau du centre commercial que l'on regarde : on ne voit pas les gens des autres.</param>
        /// <param name="steps">Pour s'écarter de ceux que l'on croise.</param>
        /// <param name="isEye">La caméra est à sa place : on ne dessine pas son corps.</param>
        public void Tick(long now, StreetMap street, Camera view, float labelScale, CarView car, int level, SideSteps steps, bool isEye = false)
        {
            Transform cushion = car == null ? null : car.SeatOf(Player.CarSeat);
            Board(car, cushion);
            // Un modèle sans habitacle cache ses passagers.
            bool isShown = !isEye && (car == null || cushion != null) && street.LevelOf(transform.localPosition.z) == level;
            if (body.activeSelf != isShown) body.SetActive(isShown);
            // Assis dans une voiture, il n'est ni couché ni sur un brancard.
            BodyState posture = car != null ? BodyState.Standing : Player.Body;
            bool isLying = posture == BodyState.Lying || posture == BodyState.OnStretcher;
            player.Cuff(Player.Body == BodyState.Cuffed);
            Lay(posture);
            if (car != null)
            {
                body.transform.localPosition = Vector3.zero;
                body.transform.localRotation = Quaternion.identity;
            }
            if (car != null)
            {
                transform.localPosition = car.transform.localPosition;
                if (cushion != null)
                {
                    // Un peu plus petit et plus bas que debout, pour que les têtes passent sous le toit.
                    bool isMoto = car.Car.Model.IsMoto;
                    float fit = isMoto ? 1f : Mathf.Min(1f, CabinHeight / Player.Look.Height) * (car.Car.Model.IsLow ? LowFit : 1f);
                    transform.localScale = Vector3.one * fit;
                    // Sur une moto, on penche avec elle ; le modèle, lui, regarde vers l'arrière.
                    transform.rotation = isMoto ? cushion.rotation * Quaternion.Euler(0f, 180f, 0f) : car.transform.rotation * Quaternion.Euler(car.Car.Model.IsLow ? -LowRecline : 0f, 0f, 0f);
                    transform.position = cushion.position - transform.up * (CushionHeight * fit + (Player.CarSeat > 1 ? RearDrop : 0f));
                    float inside = Mathf.SmoothStep(0f, 1f, (Time.time - boardedAt - StandSeconds) / SlideSeconds);
                    if (inside < 1f)
                    {
                        // Debout devant la portière ouverte, puis il se glisse sur son siège.
                        transform.position = Vector3.Lerp(car.BesideOf(Player.CarSeat), transform.position, inside);
                        transform.localScale = Vector3.one * Mathf.Lerp(1f, fit, inside);
                        player.HasFloor = false;
                        player.Play(inside > 0f ? "Sit" : "Idle");
                        player.Tick(Time.deltaTime);
                        ShowDish(0);
                        carried?.Show(0);
                        ShowLabels(view, labelScale, LabelHeight);
                        return;
                    }
                    player.HasFloor = false;
                    player.Play(isMoto ? "Ride" : "Sit");
                    player.Tick(Time.deltaTime);
                }
                ShowDish(0);
                carried?.Show(0);
                ShowLabels(view, labelScale, RoofLabelHeight + Player.CarSeat * RoofLabelStep - (transform.position.y - car.transform.position.y));
                return;
            }
            transform.localScale = Vector3.one;
            if (carried == null && Player.Carry > 0) carried = Groceries.Add(player.Body, transform, shapes);
            carried?.Show(isShown && !isLying && Player.Body == BodyState.Standing ? Player.Carry : 0);
            bool walking = Player.Walk.At(now, out MapPoint position, out MapPoint direction);
            var goal = new Vector3(position.X, 0f, position.Y);
            float ground = Footing.Step(transform.localPosition.y, position.X, position.Y);
            bool isSeated = !walking && Player.Seat != RemotePlayer.NoSeat;
            if (isSeated)
            {
                StreetSeat seat = street.Seats[Player.Seat];
                goal = new Vector3(seat.Place.X, SitDrop, seat.Place.Y);
                direction = seat.Facing;
            }
            else if (!walking && Time.unscaledTime < facesUntil) direction = facing;
            PrisonActivity activity = walking ? null : PrisonActivity.At(Player.Doing);
            if (activity != null)
                direction = street.NearestUse(position, float.MaxValue, place => place.Activity == activity)?.Facing ?? direction;
            WorkTask task = walking ? null : WorkTask.At(Player.Doing);
            if (task != null) direction = street.NearestUse(position, float.MaxValue, place => place.Task == task)?.Facing ?? direction;
            bool isOnStage = task != null && task.Id.StartsWith("act_", System.StringComparison.Ordinal);
            if (isOnStage && task.Id == "act_fauteuil") goal.y = SitDrop;
            player.Work(task != null && !isOnStage);
            if (task != null || shownTask != null) ShowTask(isOnStage ? null : task);
            else if (shownActivity == null && activity == null) ShowDish(isSeated ? Player.Dish : (byte)0);
            else ShowActivity(activity);
            if (!IsRiding) TakeEscalator(street, goal);
            if (IsRiding)
            {
                Ride();
                ShowLabels(view, labelScale, LabelHeight);
                return;
            }
            if (isClimbing)
            {
                isClimbing = false;
                player.Body.GetComponent<Person>().StepOn(null);
            }
            // Le joueur garde sa place : ce sont les autres qui s'écartent de lui. Un corps porté, menotté ou soigné reste où il est.
            bool isHeld = isMine || isSeated || isLying || activity != null || task != null || Player.Body != BodyState.Standing;
            bool isJoined = Join(walking, goal, now, out Vector3 beside, out MapPoint toward);
            Vector3 step = StepTo(isJoined ? beside - goal : Vector3.zero, walking);
            goal += stray + steps.Of(transform, goal, walking ? new Vector3(direction.X, 0f, direction.Y) : Vector3.zero, isHeld || isJoined, Time.deltaTime);
            if (isJoined) direction = toward;
            // Une correction du serveur se fait en glissant ; un vrai saut (changement d'instance) est immédiat.
            float gap = (goal - transform.localPosition).magnitude;
            Vector3 next = gap > 4f ? goal : Vector3.Lerp(transform.localPosition, goal, 1f - Mathf.Exp(-15f * Time.deltaTime));
            // Il monte sur la bordure ou la dalle qu'il a sous les pieds.
            if (!isSeated) next.y = gap > 4f ? Footing.At(goal.x, goal.z) : ground;
            transform.localPosition = next;
            if (direction.X != 0f || direction.Y != 0f)
                transform.localRotation = Quaternion.Slerp(transform.localRotation,
                    Quaternion.LookRotation(new Vector3(direction.X, 0f, direction.Y)), 1f - Mathf.Exp(-10f * Time.deltaTime));
            player.HasFloor = !isLying;
            bool isTalking = false;
            Vector3 ear = view.transform.position + view.transform.forward * EarMeters;
            if (isLying) player.Play("Idle", 0.6f);
            else if (walking) player.Move(Player.Walk.Speed, Player.Look.Height);
            // À reculons quand il s'éloigne de celui qu'il regarde.
            else if (isStepping && !isLying && !isSeated) player.Play("Walk", Vector3.Dot(step, transform.localRotation * Vector3.forward) < 0f ? -StepRate : StepRate);
            else if (IsChatting && !isJoined && activity == null && task == null)
            {
                Chat.Tick(player, worn, Chat.IsMyTurn(now, true), 0.9f, isSeated);
                if (Chat.Laughs(now, ref lastTurn))
                {
                    player.Perform(Gesture.Laugh);
                    Sounds.Play(worn.Sex % 2 == 0 ? "vie_rire_f" : "vie_rire_h", 0.4f);
                }
                isTalking = true;
            }
            // Un message écrit se murmure ; de vive voix, on n'entend que le joueur.
            else if ((voice.activeSelf || Time.unscaledTime < speaksUntil) && !isJoined && activity == null && task == null)
            {
                Chat.Tick(player, worn, true, voice.activeSelf ? 0f : Chat.Loudness((transform.position - ear).magnitude), isSeated);
                isTalking = true;
            }
            else if (isOnStage)
            {
                Perform(task.Id);
                isTalking = true;
            }
            else player.Play(isSeated ? "Sit" : activity != null && activity.IsWork ? "Clap" : "Idle");
            if (!isTalking) player.Do(Habit.None);
            player.Tick(Time.deltaTime);

            ShowLabels(view, labelScale, isSeated ? SeatedLabelHeight : LabelOf(posture));
        }

        float nextGesture;

        /// <summary>Ses gestes pendant une prestation : chacun sa façon de tenir la scène.</summary>
        void Perform(string mark)
        {
            Gesture[] gestures = { Gesture.Point, Gesture.Wave };
            switch (mark)
            {
                case "act_chant":
                    player.Play("Dance");
                    player.Do(Habit.None);
                    break;
                case "act_danse": player.Play("Dance", 1.15f); player.Do(Habit.None); break;
                case "act_cabine": player.Play("Talk"); player.Do(Habit.Sway); gestures = new[] { Gesture.HandsUp }; break;
                case "act_rire": player.Play("Talk"); player.Do(Habit.None); gestures = new[] { Gesture.Laugh, Gesture.Point, Gesture.Refuse }; break;
                case "act_podium": player.Play("Idle"); player.Do(Habit.Spin); break;
                case "act_realiser": player.Play("Arms"); player.Do(Habit.Listen); gestures = new[] { Gesture.Point, Gesture.Clap }; break;
                case "act_jouer": player.Play("Talk"); player.Do(Habit.None); gestures = new[] { Gesture.Anger, Gesture.Laugh, Gesture.Refuse, Gesture.Beckon }; break;
                case "act_manette": player.Play("Idle"); player.Do(Habit.Handle); gestures = new[] { Gesture.Anger, Gesture.HandsUp }; break;
                case "act_ballon": player.Play("Walk", 1.7f); player.Do(Habit.None); gestures = new[] { Gesture.Point, Gesture.HandsUp }; break;
                case "act_fauteuil": player.Play("Sit"); player.Do(Habit.None); gestures = new[] { Gesture.Laugh, Gesture.Clap }; break;
                default: player.Play("Talk"); player.Do(Habit.Listen); break;
            }
            if (Time.time < nextGesture) return;
            nextGesture = Time.time + 5f + (Player.Id.Length > 0 ? Player.Id[0] % 4 : 0);
            if (Time.time > 1f && mark != "act_danse") player.Perform(gestures[(int)(Time.time / 5f) % gestures.Length]);
        }

        /// <summary>Le serveur l'a déjà posé à l'autre niveau : à l'écran, il prend le temps de monter ou de descendre.</summary>
        void TakeEscalator(StreetMap street, Vector3 goal)
        {
            const float reach = 4f;
            int from = street.LevelOf(transform.localPosition.z), to = street.LevelOf(goal.z);
            if (from == to) return;
            foreach (StreetPlace place in street.Places)
            {
                bool isCabin = place.Lift == LiftKind.Elevator;
                if (place.Use != PlaceUse.Lift || !isCabin && street.LevelOf(place.Target.Y) != to) continue;
                var foot = new Vector3(place.Entrance.X, 0f, place.Entrance.Y);
                if ((foot - transform.localPosition).sqrMagnitude > reach * reach) continue;
                rideFrom = foot;
                rideAt = Time.time;
                isInCabin = isCabin;
                isClimbing = false;
                if (isCabin)
                {
                    rideTo = foot + Vector3.forward * ((to - from) * street.LevelDepth);
                    return;
                }
                // Les marches ne sont dessinées qu'au niveau du bas : pour descendre, il part donc de leur sommet, vu d'en bas.
                bool isUp = to > from;
                if (!isUp) rideFrom += new Vector3(0f, StreetMap.LevelHeight, (to - from) * street.LevelDepth);
                rideTo = new Vector3(place.Target.X, isUp ? StreetMap.LevelHeight : 0f, isUp ? place.Target.Y - (to - from) * street.LevelDepth : place.Target.Y);
                isClimbing = place.Lift == LiftKind.StairsUp || place.Lift == LiftKind.StairsDown;
                return;
            }
        }

        void Ride()
        {
            if (isInCabin)
            {
                RideCabin();
                return;
            }
            // La pente ne commence qu'après le palier.
            const float flat = 0.17f;
            float t = (Time.time - rideAt) / (isClimbing ? StairSeconds : RideSeconds);
            Vector3 place = Vector3.Lerp(rideFrom, rideTo, t);
            place.y = Mathf.Lerp(rideFrom.y, rideTo.y, (t - flat) / (1f - 2f * flat));
            if (isClimbing) place.y += StairFeet.LiftOf(((rideTo.y > rideFrom.y ? t : 1f - t) - flat) / (1f - 2f * flat) * MarketSteps, MarketSteps, StreetMap.LevelHeight / MarketSteps);
            transform.localPosition = place;
            Vector3 way = rideTo - rideFrom;
            way.y = 0f;
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(way), 1f - Mathf.Exp(-10f * Time.deltaTime));
            if (isClimbing) StepOnStairs(t, flat, way);
            player.Play(isClimbing || t < flat / 2f || t > 1f - flat / 2f ? "Walk" : "Idle");
            player.Tick(Time.deltaTime);
        }

        /// <summary>Les marches du modèle escalier_marche.</summary>
        const int MarketSteps = 26;

        /// <summary>Les marches se comptent depuis le bas, à la montée comme à la descente.</summary>
        void StepOnStairs(float t, float flat, Vector3 way)
        {
            const int count = MarketSteps;
            bool isUp = rideTo.y > rideFrom.y;
            Vector3 low = isUp ? rideFrom : rideTo, along = isUp ? way : -way;
            float slope = 1f - 2f * flat, done = isUp ? t : 1f - t;
            feet.Set(count, step => low + along * (flat + (step + 0.5f) / count * slope) + Vector3.up * (StreetMap.LevelHeight * Mathf.Clamp(step + 1, 0, count) / count),
                (done - flat) / slope * count, way.normalized, transform.parent);
            player.Body.GetComponent<Person>().StepOn(t < 0.98f ? feet : null);
        }

        /// <summary>Il entre dans la cabine, se retourne, les portes se ferment ; elles se rouvrent à l'autre niveau et il ressort.</summary>
        void RideCabin()
        {
            const float walkIn = 0.6f, inside = 1.9f, change = 3f, walkOut = 3.7f, end = 5.1f, depth = 2.5f, floor = 0.08f;
            float s = Time.time - rideAt;
            bool isThere = s >= change;
            Vector3 door = isThere ? rideTo : rideFrom;
            float deep = isThere ? 1f - Mathf.InverseLerp(walkOut, end, s) : Mathf.InverseLerp(walkIn, inside, s);
            transform.localPosition = door + new Vector3(0f, deep > 0.45f ? floor : 0f, depth * deep);
            Quaternion toward = Quaternion.LookRotation(s < inside ? Vector3.forward : Vector3.back);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, toward, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (s < inside + 0.2f || s > change + 0.1f && s < end + 0.2f) MallLift.Open(transform.parent, door);
            player.Play(deep > 0f && deep < 1f ? "Walk" : "Idle", 1.1f);
            player.Tick(Time.deltaTime);
        }

        void ShowLabels(Camera view, float labelScale, float height)
        {
            Vector3 screen = view.WorldToScreenPoint(transform.position + Vector3.up * height);
            bool visible = body.activeSelf && screen.z > 0f && screen.z < 45f;
            if (nameTag.gameObject.activeSelf != visible) nameTag.gameObject.SetActive(visible);
            nameTag.anchoredPosition = new Vector2(screen.x, screen.y) * labelScale;
            if (bubble.gameObject.activeSelf && Time.unscaledTime > bubbleUntil) bubble.gameObject.SetActive(false);
        }

        /// <summary>Le plat commandé s'affiche au-dessus de son prénom.</summary>
        void ShowDish(byte number)
        {
            if (number == shownDish) return;
            shownDish = number;
            dish.gameObject.SetActive(number > 0);
            if (number > 0) dish.sprite = Ui.Sprite("Objets/" + MaquisMenu.PictureOf(Dish.All[number - 1]));
        }

        void ShowTask(WorkTask task)
        {
            if (task == shownTask) return;
            shownTask = task;
            dish.gameObject.SetActive(task != null);
            if (task != null) dish.sprite = Ui.Sprite("Icones/" + task.Icon);
        }

        void ShowActivity(PrisonActivity activity)
        {
            if (activity == shownActivity) return;
            shownActivity = activity;
            dish.gameObject.SetActive(activity != null);
            if (activity != null) dish.sprite = Ui.Sprite("Icones/" + activity.Icon);
        }

        /// <summary>Il monte ou descend : la portière de sa place s'ouvre, et se referme derrière lui.</summary>
        void Board(CarView car, Transform cushion)
        {
            if (car == lastCar && (car == null || Player.CarSeat == lastSeat)) return;
            bool wasHere = isPlaced;
            isPlaced = true;
            if (car != null && cushion != null && lastCar == null && wasHere && (transform.position - car.transform.position).magnitude < BoardMeters && car.Swing(Player.CarSeat)) boardedAt = Time.time;
            else if (car == null && lastCar != null)
            {
                lastCar.Swing(lastSeat);
                boardedAt = -10f;
            }
            else boardedAt = -10f;
            lastCar = car;
            lastSeat = Player.CarSeat;
        }

        public bool IsHit(Ray ray, out float distance)
        {
            bool isLying = Player.Body == BodyState.Lying || Player.Body == BodyState.OnStretcher;
            var bounds = isLying ? new Bounds(transform.position + Vector3.up * 0.5f, new Vector3(1.8f, 1f, 1.8f)) : new Bounds(transform.position + Vector3.up * 0.9f, new Vector3(0.8f, 1.8f, 0.8f));
            return bounds.IntersectRay(ray, out distance);
        }

        void OnDestroy()
        {
            player?.Dispose();
            if (nameTag != null) Destroy(nameTag.gameObject);
        }
    }
}
