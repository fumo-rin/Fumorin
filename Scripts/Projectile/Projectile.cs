using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
/*                                    =-@@@@@@@@@@@@@@@@@@                                          
                         @@@@@@@@@@@@@@@@@%@@@@@@@@@@@@@@@@@@@@                                
                         @######%##%%%%%%%%%%%%%@%%#########%@@@@@@                            
                         @@#%%%%###%########*+=+%@@@@@@@%########%@@@@@                        
                         @@%%%%%%##*+*+==---:--: .:-==#@@@@%#*%%%%###%@@@                      
                         @@%%####**+===-===+====++==--.  .+@@@%*#%##*##%@@@                    
                         @@##%#%%##*++=====++++++========-. .#@@@@@%%%##*@@@                   
                         @@%%%##*++-.:-:-::.:::::::::-:----=-.:*###%@@%%@@                     
                         @@###**+-:-----------------:::------::+*@%#@@@%@                      
 Headless                @@###**=.::-------------=-=---------::..-==#%%%@                      
Generic ish              @%###+=--::::-----:::::.::------::----::.-+%###@                      
    Projectile          @@#*#*-::::----:-:::::::::::::::::::::--:.:=%%%%@                      
         System         @@#+*+.:::::::-:-:-:----:::::::::::::::::.:-#%%#@                      
                       @@#*-=-:-:--::::::::--------::::::::::----:::*%%%@                      
  From                 @#*+-==-=-:-::--::-------:--::::-:.::---=-:-=*%%@@@                     
    Hell               @*++===-=-----==-:::::::::::-------:::---:--+@@@@@                      
                      @@+*+===-----:::--:..:::::::-:------::::--:-=@@                          
                      @@+#+-===++=++=-+*+-:::----:::::----------::+@-                          
    Death             @@#*+==-===:::--=+*+=----=-----:-=-:.:..:-:-#@                           
       Ahead.           @@%=====-=+*=-...:+*+-:=-:.:=--+=-::...:--=@@                           
                        *@@===--=#@@@@@@@#*##+*++=+***#@@#+===++=+@=                           
                          @=::---+**%#%%%#+=---===+#***#%%*+---==+@                            
                          @@%+=+*#*+*%@@#+---:-:::-*####**+===---@@                            
                          @+@%%#%@@@*-    ..........-==+*#%##%@@@@                             
                          @:..:.  .*@@@@@#+::::::====--:.. ..:=+*@                             
                         @@=.          =%@@@@@@@@@@@@*-..        -@@                           
                       @@@  .:++#@@@@@@@%%%##%%%%%%%@%####**=.     #@                          
                         @@@@@@@@@@##%%@@@%%##%%%%%%###%@@@@@@@#@@@@@                          
                         @@%#%%%##*#*******########*#******+*%@@@                              
                          @@%%##***###****#####*******#########@                               
                           @@@@%%##*#######***#***##%@@@@@@@@@#@@=                             
                            @@%%%%@@@@@%%#######*##%%#++++*+#%%#@@%                            
                            @@#%%####%%@@@@%##***#%#+-:....      :@@                           
                             @==-::.     .*%@@#*#**+=-.:...::...-@@@                           
                             @@-......:..  .=@@@###+--:::::::-=@@@                             
                              :@@==::::.  ....=@@#+:......::==%@                               
                               @@====-=*%*         .*@@@+-=-:..@@                              
                                @%:.::.:+#@@@@@@@@@@@  @@=::...+@                              
                                 @*. . ..=@%            .@:...:#@                              
                                 *@@@#:=@@               @@@@@@@@                              
                                     @@@@                  */
namespace rinCore.Bullet
{
    public record RSTG_SweepLoot(List<Vector2> points, Vector2? senderPoint, SweepMode mode = SweepMode.SweepNoFlash) : IRinEvent;
    public record RProj_Global_Clear(Rect? clear) : IRinEvent;
    #region Events
    public record RSTG_Graze_Frame(int count, Vector2 firstPosition) : IRinEvent;
    public partial class Projectile
    {
    }
    #endregion
    #region Offscreen Action & Clear Extras
    public partial class Projectile
    {
        public float? ExtraClearRadius;
        public Action<OffscreenActionData> WhenOffscreen;
        public struct OffscreenActionData
        {
            public Projectile SenderProjectile;
            public Vector2 ValidPosition;
            public Vector2 LastVelocity;
            public Vector2 WallHitNormal;
            public float NewExtraClearRadius;
        }
    }
    #endregion
    #region Extended Actions & Utilities
    public partial class Projectile
    {
        public bool Action_UnsafeClone(Projectile p, out Projectile clone)
        {
            return CreateFrom(p, out clone);
        }
        public Projectile Action_Bounce(Vector2 normal, float bounce)
        {
            float speed = _regularVelocity.magnitude;
            _regularVelocity = _regularVelocity.Bounce(normal, bounce).ScaleToMagnitude(speed);
            return this;
        }

        public Projectile Action_AddRotation(float angle)
        {
            _regularVelocity = _regularVelocity.Rotate2D(angle);
            return this;
        }

        public Projectile Action_ModifySpeed(float multiplier)
        {
            _regularVelocity = _regularVelocity.ScaleToMagnitude(_regularVelocity.magnitude * multiplier);
            return this;
        }
        public Projectile Action_ChangeVelocity(Vector2 v)
        {
            _regularVelocity = v;
            return this;
        }

        public Projectile Action_ShiftForward(float distance)
        {
            Vector2 dist = VelocityNotZero.ScaleToMagnitude(distance);
            SetNewPosition(_currentPosition + dist, false);
            return this;
        }

        public void AddForward(float forward)
        {
            if (forward != 0f)
            {
                Vector2 diff = VelocityNotZero.ScaleToMagnitude(forward);
                SetNewPosition(diff + _currentPosition, true);
            }
        }

        public Vector2 VelocityNotZero
        {
            get
            {
                if (_regularVelocity != Vector2.zero)
                {
                    return _regularVelocity;
                }
                return Vector2.down;
            }
        }

        public void SetNewPosition(Vector2 position, bool overrideLastPosition = false)
        {
            PreviousPosition = _currentPosition;
            if (overrideLastPosition)
            {
                PreviousPosition = position;
            }
            _currentPosition = position;
        }

        public static void ModifyVelocity(Projectile p, Vector2 newVelocity)
        {
            p._regularVelocity = newVelocity;
        }
    }
    #endregion
    #region Factory Helper
    public class ProjectileFactory
    {
        public static Projectile.ArcSettings Arc(float centerAimAngle, float arcSize, int shotCount, float projectileSpeed)
        {
            return
              new Projectile.ArcSettings(
                centerAimAngle - (arcSize * 0.5f),
                centerAimAngle + (arcSize * 0.5f),
                arcSize / Mathf.Clamp(shotCount - 1, 1, 9999),
                projectileSpeed);
        }
        public static Projectile.SingleSettings Single(float addedAngle, float projectileSpeed)
            => new Projectile.SingleSettings(addedAngle, projectileSpeed);
        public static Projectile.CircleSettings Circle(float addedAngle, int segments, float projectileSpeed)
            => new Projectile.CircleSettings(addedAngle, segments, projectileSpeed);
    }
    #endregion
    #region Projectile Mod
    public interface IProjectileMod
    {
        public float Duration { get; }
        public bool Sequential { get; }
        public void Run(Projectile p, float deltaTime, ref float elapsed);
    }
    public partial class Projectile
    {
        [System.Serializable]
        struct appliedSweep
        {
            public HashSet<(float, byte)> sweeps;
            public float EndTime => sweeps?.DefaultIfEmpty().Max(x => x.Item1) ?? 0f;
            public byte Loot => sweeps?.DefaultIfEmpty().Max(x => x.Item2) ?? 0;
            public void ApplySweep(FEB_WhenProjectileSweep s)
            {
                sweeps ??= new();
                sweeps.RemoveWhere(x => Time.time >= x.Item1);
                sweeps.Add((s.packet.Duration + Time.time, s.packet.Loot));
            }
            public bool Sweeping => Time.time < EndTime;
        }
        static appliedSweep sweep;
        [Initialize(100)]
        static void reinit()
        {
            sweep = new()
            {
                sweeps = new()
            };
            RinBus.Bind<FEB_WhenProjectileSweep>((a) =>
            {
                sweep.ApplySweep(a);
            });
        }
        public List<IProjectileMod> mods = null;
        public partial struct Mods
        {
            public struct Accelerate : IProjectileMod
            {
                public float TargetSpeed;
                public float Acceleration;
                public float Duration;
                public bool Sequential;
                float IProjectileMod.Duration => Duration;
                bool IProjectileMod.Sequential => Sequential;
                public void Run(Projectile p, float deltaTime, ref float elapsed)
                {
                    Vector2 target = p._regularVelocity.ScaleToMagnitude(TargetSpeed);
                    p._regularVelocity = p._regularVelocity.MoveTowards(target, Acceleration);
                    elapsed += deltaTime;
                }
            }
            public struct DFK_Cancel : IProjectileMod
            {
                public float Duration;
                public float Radius;
                public FumoUnit.UFaction clearForFaction;
                float IProjectileMod.Duration => Duration;
                bool IProjectileMod.Sequential => Sequential;
                public bool Sequential;
                public bool ClearSenderProjectile;
                [ThreadStatic] static List<Vector2> points;
                public void Run(Projectile p, float deltaTime, ref float elapsed)
                {
                    if (!p.IsValid) return;
                    var self = this;

                    points ??= new List<Vector2>();
                    points.Clear();

                    ProjectileRunner.DestroyProjectiles(
                        cand => cand.IsValid
                             && cand.Faction.IsFriendlyWith(self.clearForFaction)
                             && cand.FinalizedPosition.SquareDistanceToLessThan(p.FinalizedPosition, self.Radius),

                        destroyedList =>
                        {
                            points.AddRange(destroyedList.Select(x => x.FinalizedPosition));
                            if (self.ClearSenderProjectile && destroyedList.Count > 0) p.IsValid = false;
                        });

                    if (points.Count > 0)
                    {
                        new RSTG_SweepLoot(points, null, SweepMode.Seal).Publish();
                    }
                }
            }
            public struct Rotate : IProjectileMod
            {
                public float TotalArcSizeDegrees;
                public float Duration;
                public bool Sequential;
                float IProjectileMod.Duration => Duration;
                bool IProjectileMod.Sequential => Sequential;
                public void Run(Projectile p, float deltaTime, ref float elapsed)
                {
                    float step = TotalArcSizeDegrees / Duration;
                    p.Action_AddRotation(step * deltaTime);
                    elapsed += deltaTime;
                }
            }
            public struct Wait : IProjectileMod
            {
                public float Duration;

                float IProjectileMod.Duration => Duration;
                bool IProjectileMod.Sequential => true;
                public void Run(Projectile p, float deltaTime, ref float elapsed)
                {
                    elapsed += deltaTime;
                }
            }
        }
        public static void RunMods(Projectile p, float deltaTime)
        {
            if (p.mods == null || p.mods.Count == 0)
                return;

            float time = Time.time - p.spawnTime;
            float sequenceTime = 0f;

            for (int i = 0; i < p.mods.Count; i++)
            {
                IProjectileMod mod = p.mods[i];
                if (mod == null)
                    continue;

                float duration = Mathf.Max(0f, mod.Duration);

                if (mod.Sequential)
                {
                    float start = sequenceTime;
                    float end = start + duration;

                    if (time >= start && time < end)
                    {
                        float elapsed = Mathf.Clamp(time - start, 0f, duration);
                        mod.Run(p, elapsed - (elapsed - deltaTime), ref elapsed);
                    }

                    sequenceTime = end;
                }
                else
                {
                    if (time < 0f || time >= duration)
                        continue;

                    float elapsed = Mathf.Clamp(time, 0f, duration);
                    mod.Run(p, deltaTime, ref elapsed);
                }
            }
        }
    }
    #endregion
    #region Run Batch
    public partial class Projectile
    {
        [HideInInspector] public int? UnitHitCount;
        HashSet<Transform> multiHitUnitTracker = null;

        static RaycastHit2D[] hits = new RaycastHit2D[15];
        static ContactFilter2D batchContactFilter = new ContactFilter2D()
        {
            useLayerMask = true,
            useTriggers = true
        };
        public struct Settings
        {
            public LayerMask hitLayers;
            public RProj_Global_Clear GlobalClear;
            public Settings(LayerMask mask)
            {
                hitLayers = mask;
                GlobalClear = null;
            }
        }
        static HashSet<int> grazedProjectiles;
        public static void ShiftAllProjectiles(IEnumerable<Projectile> projCollection, Vector2 shift)
        {
            if (projCollection == null) return;
            foreach (var proj in projCollection)
            {
                if (proj == null || !proj.IsValid)
                    continue;

                proj._currentPosition += shift;
            }
        }
        public static void ProcessBatch(List<Projectile> projCollection, float batchDT, Settings settings, Action<IProjectileHit> extraHitAction)
        {
            if (projCollection == null || projCollection.Count == 0)
                return;

            if (grazedProjectiles == null)
                grazedProjectiles = new();

            int grazeCount = 0;
            Vector2? firstGraze = null;
            bool graze = FumoUnit.PlayerAs(out FumoUnit player) && player.IsAlive;
            Vector2 fallbackGraze = player == null ? Vector2.zero : player.CenterOrCurrentPosition;

            batchContactFilter.useTriggers = true;
            batchContactFilter.useLayerMask = true;

            int count = projCollection.Count;
            for (int pIdx = 0; pIdx < count; pIdx++)
            {
                Projectile proj = projCollection[pIdx];
                if (proj == null || !proj.IsValid)
                    continue;

                float dt = batchDT * proj.SpeedMod;
                Vector2 pos = proj.FinalizedPosition;
                float extraClear = proj.ExtraClearRadius ?? 0f;

                if (settings.GlobalClear.clear is Rect baseClearRect)
                {
                    Rect? activeClearBox = extraClear != 0f
                        ? baseClearRect.Shrink(-extraClear, -extraClear)
                        : baseClearRect;

                    if (!activeClearBox?.Contains(pos) ?? false)
                    {
                        if (proj.WhenOffscreen is not null)
                        {
                            Vector2 validPos = proj.HasPreviousPosition(out Vector2 prevPos) ? prevPos : pos;
                            Vector2 hitNormal = (activeClearBox?.OuterNormal(in pos, out Vector2 n2) ?? false) ? n2 : Vector2.down;

                            proj.WhenOffscreen.Invoke(new OffscreenActionData
                            {
                                SenderProjectile = proj,
                                LastVelocity = proj.FinalizedVelocity,
                                ValidPosition = validPos,
                                WallHitNormal = -hitNormal,
                                NewExtraClearRadius = extraClear + 1f
                            });
                        }

                        proj.IsValid = false;
                        continue;
                    }
                }

                if (graze && !grazedProjectiles.Contains(proj.SpawnIndex) &&
                    proj.Faction.IsHostileWith(player.AssignedFaction) &&
                    pos.SquareDistanceToLessThan(player.CenterOrCurrentPosition, 1.15f))
                {
                    firstGraze ??= pos;
                    grazedProjectiles.Add(proj.SpawnIndex);
                    grazeCount++;
                }

                RunMods(proj, dt);

                Vector2 startPos = proj.FinalizedPosition;
                proj.PreviousPosition = startPos;
                Vector2 moveDelta = dt * proj.FinalizedVelocity;
                Vector2 endPos = startPos + moveDelta;
                proj._currentPosition = endPos;

                float travelDistance = moveDelta.magnitude;
                Vector2 castDirection = travelDistance > 0.0001f ? moveDelta / travelDistance : Vector2.zero;

                batchContactFilter.SetLayerMask(settings.hitLayers);

                int hitsCount = Physics2D.CircleCast(startPos, proj.data.CollisionRadius, castDirection, batchContactFilter, hits, travelDistance);

                for (int i = 0; i < hitsCount; i++)
                {
                    RaycastHit2D hit = hits[i];
                    Transform hitTrans = hit.transform;
                    if (hitTrans == null) continue;

                    if (!hitTrans.TryGetComponent(out IProjectileHit ihit))
                    {
                        proj.IsValid = false;
                        ProjectileRenderer.HitParticle(hit.point - hit.normal.ScaleToMagnitude(.05f), hit.normal, new()
                        {
                            colorOverride = null,
                            forceMultiplier = 1f
                        });
                        break;
                    }

                    if (ihit.PHitFaction.IsFriendlyWith(proj.Faction) || proj.Sender == (object)ihit)
                        continue;

                    if (proj.UnitHitCount?.CompareTo(0) > 0)
                    {
                        var tracker = proj.multiHitUnitTracker ??= new HashSet<Transform>();
                        Transform rootEnemy = hitTrans.root;
                        if (tracker.Contains(rootEnemy))
                        {
                            continue;
                        }
                        tracker.Add(rootEnemy);

                        bool multiHit = ihit.TryProjectileHit(new()
                        {
                            Damage = proj.FinalDamage,
                            Sender = proj.Sender,
                            Normal = hit.normal,
                            Point = hit.point
                        }, out _);

                        if (multiHit)
                        {
                            ProjectileRenderer.HitParticle(hit.point, hit.normal, new()
                            {
                                colorOverride = null,
                                forceMultiplier = 1f
                            });

                            extraHitAction?.Invoke(ihit);
                            proj.UnitHitCount--;
                            if (proj.UnitHitCount <= 0)
                            {
                                proj.IsValid = false;
                                break;
                            }
                            continue;
                        }
                    }

                    bool unitHit = ihit.TryProjectileHit(new()
                    {
                        Damage = proj.FinalDamage,
                        Sender = proj.Sender,
                        Normal = hit.normal,
                        Point = hit.point
                    }, out _);
                    if (unitHit)
                    {
                        ProjectileRenderer.HitParticle(hit.point, hit.normal, new()
                        {
                            colorOverride = null,
                            forceMultiplier = 1f
                        });

                        proj.IsValid = false;
                        extraHitAction?.Invoke(ihit);
                        break;
                    }
                }
            }

            if (grazeCount > 0)
            {
                new RSTG_Graze_Frame(grazeCount, firstGraze ?? fallbackGraze).Publish();
            }
        }
    }
    #endregion

    public static class FactionExtension
    {
        public static bool IsFriendlyWith(this FumoUnit.UFaction fac, FumoUnit.UFaction other) => fac is not FumoUnit.UFaction.None && fac == other;
        public static bool IsHostileWith(this FumoUnit.UFaction fac, FumoUnit.UFaction other) => fac is FumoUnit.UFaction.None || fac != other;
    }
    public enum SweepMode
    {
        Dummy = 0,
        Sweep = 100,
        SweepNoFlash = 130,
        LingeringSweep = 200,
        Seal = 300,
    }
    public interface IParticleRenderItem
    {
        public bool SkipRender { get; }
        public Vector2 Render_Position { get; }
        public float Render_Angle { get; }
        public float Render_Size { get; }
    }
    public partial class Projectile : IParticleRenderItem
    {
        public static int CurrentIndex;
        public int SpawnIndex { get; private set; }
        public struct HitPacket
        {
            public FumoUnit Sender;
            public Vector2 Point;
            public Vector2 Normal;
            public float Damage;
            public HitPacket(float damage, Vector2 position)
            {
                this.Sender = null;
                this.Point = position;
                this.Damage = damage;
                this.Normal = Vector2.down;
            }
        }
        public float FinalDamage => BaseDamage * (Sender is not null and IDamageMod mod ? mod.DamageMod : 1f);
        public float BaseDamage = 1f;
        public FumoUnit Sender;
        public Color32? FlareColor;
        public Color32? FixedColorMod;
        public ProjectileDefine data;
        public FumoUnit.UFaction Faction => Sender == null ? FumoUnit.UFaction.Default : Sender.AssignedFaction;
        public float spawnTime;
        public float animationOffsetSeconds;

        public bool IsValid { get; set; }
        public bool Sealable;
        public Vector2 Render_Position => FinalizedPosition;
        public float Render_Angle => FastAtan2Deg(_regularVelocity.x, _regularVelocity.y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float FastAtan2Deg(float y, float x)
        {
            float angle = math.atan2(y, x) * Mathf.Rad2Deg;
            return angle < 0f ? angle + 360f : angle;
        }
        public float Render_Size => 1f;
        Vector2 _currentPosition;
        public float SpeedMod = 1f;
        public bool SkipRender => !IsValid;
        public Vector2 FinalizedPosition
        {
            get
            {
                return _currentPosition;
            }
        }
        public Vector2 _regularVelocity { get; private set; }
        public Vector2 ExtraVelocity;
        Vector2? PreviousPosition = null;
        Vector2? PreviousFinalizedVelocity;
        public bool HasPreviousPosition(out Vector2 pos)
        {
            pos = PreviousPosition ?? default;
            return pos != default;
        }
        public Vector2 FinalizedVelocity
        {
            get
            {
                Vector2 vec = _regularVelocity + ExtraVelocity;
                if (vec == Vector2.zero)
                {
                    vec = PreviousFinalizedVelocity ?? Vector2.down;
                }
                PreviousFinalizedVelocity = vec;
                return vec;
            }
        }
        public interface IProjectileHit
        {
            public FumoUnit.UFaction PHitFaction => (this is FumoUnit f) ? f.AssignedFaction : FumoUnit.UFaction.None;
            public Transform HitTransform => (this is Component comp) ? comp.transform : null;

            public bool TryProjectileHit(Projectile.HitPacket packet, out float processedDealtDamage);
        }
        public struct SweepPacket
        {
            public bool WithEffect;
            public byte Loot;
            public float Duration;
        }
        public record FEB_WhenProjectileSweep(SweepPacket packet) : IRinEvent;
        public static void SweepAll(SweepPacket packet)
        {
            ProjectileRunner.DestroyProjectiles(null, new Action<List<Projectile>>(p =>
            {
                if (p == null || p.Count == 0) return;

                var pts = new List<Vector2>(p.Count);
                for (int i = 0; i < p.Count; i++)
                {
                    if (RNG.Byte255 < packet.Loot)
                    {
                        pts.Add(p[i].FinalizedPosition);
                    }
                }

                if (pts.Count > 0) new RSTG_SweepLoot(pts, null, packet.WithEffect ? SweepMode.Sweep : SweepMode.SweepNoFlash).Publish();
            }));
            new FEB_WhenProjectileSweep(packet).Publish();
        }
        public struct SealPacket
        {
            public SealPacket(FumoUnit Owner)
            {
                this.Owner = Owner;
                this.Distance = -1f;
                this.Loot = 255;
                this.Origin = Owner.CenterOrCurrentPosition;
            }
            public SealPacket(Vector2 origin)
            {
                this.Owner = null;
                this.Distance = -1f;
                this.Loot = 255;
                this.Origin = origin;
            }
            [HideInInspector]
            public Vector2 Origin;
            public FumoUnit Owner;
            public float Distance;
            public byte Loot;
        }
        public static void SealWith(SealPacket sweep)
        {
            Predicate<Projectile> nullSweeper = (x) =>

                sweep.Owner == null &&
                x.IsValid &&
                x.Sealable &&
                sweep.Distance >= 0.05f && sweep.Origin.SquareDistanceToLessThan(x.FinalizedPosition, sweep.Distance);

            Predicate<Projectile> validItem = (x) =>

                sweep.Owner != null &&
                x.IsValid &&
                x.Sealable &&
                x.Sender == sweep.Owner &&
                sweep.Distance >= 0.05f && x.Sender.CurrentPosition.SquareDistanceToLessThan(x.FinalizedPosition, sweep.Distance);

            ProjectileRunner.DestroyProjectiles(x => nullSweeper(x) || validItem(x),
                p =>
                {
                    if (p == null || p.Count == 0) return;

                    var pts = new List<Vector2>(p.Count);
                    for (int i = 0; i < p.Count; i++)
                    {
                        if (RNG.Byte255 < sweep.Loot)
                        {
                            pts.Add(p[i].FinalizedPosition);
                        }
                    }

                    if (pts.Count > 0) new RSTG_SweepLoot(pts, null, SweepMode.Sweep).Publish();
                }
            );
        }
        public struct BulletPacket
        {
            public List<IProjectileMod> Mods;
            public ProjectileDefine Define;
            public FumoUnit Sender;
            public Vector2 Position;
            public Vector2 VelocityDirection;
            public Color32? FlareColor;
            public float Damage;
            public float? SpeedMod;
            public bool Sealable;
        }
        public static Projectile BuildProjectile(BulletPacket b)
        {
            if (Dialogue.IsRunning)
            {
                return null;
            }
            if (CreateProjectile(b, out Projectile newP))
            {
                newP.BaseDamage = b.Damage;
                newP.SpawnIndex = CurrentIndex++;
                return newP;
            }
            return null;
        }
        #region Sweeping Frame Buffer
        static List<Vector2> frontBuffer = new();
        static List<Vector2> backBuffer = new();
        public static bool GetLootFrame(out RSTG_SweepLoot loot)
        {
            if (backBuffer.Count == 0)
            {
                loot = null;
                return false;
            }
            var temp = backBuffer;
            backBuffer = frontBuffer;
            frontBuffer = temp;

            backBuffer.Clear();
            loot = new RSTG_SweepLoot(frontBuffer, null, SweepMode.LingeringSweep);
            return true;
        }
        #endregion
        static bool CreateFrom(in Projectile original, out Projectile p)
        {
            p = null;
            if (original != null && original.IsValid)
            {
                p = new Projectile
                {
                    Sealable = original.Sealable,
                    Sender = original.Sender,
                    data = original.data,
                    BaseDamage = original.BaseDamage,
                    ExtraVelocity = original.ExtraVelocity,
                    FixedColorMod = original.FixedColorMod,
                    PreviousFinalizedVelocity = original.PreviousFinalizedVelocity,
                    _currentPosition = original._currentPosition,
                    PreviousPosition = original.PreviousPosition,
                    _regularVelocity = original._regularVelocity,
                    spawnTime = Time.time,
                    animationOffsetSeconds = original.animationOffsetSeconds,
                    mods = original.mods,
                    SpeedMod = original.SpeedMod <= 0f ? 1f : original.SpeedMod,
                    IsValid = true,
                    FlareColor = original.FlareColor,
                    WhenOffscreen = null
                };
                ProjectileRunner.InjectProjectile(p);
                return true;
            }
            return p != null && p.IsValid;
        }
        static bool CreateProjectile(BulletPacket b, out Projectile p)
        {
            void Cancel(Vector2 position, Vector2 direction)
            {
                ProjectileRenderer.BulletCancelParticle(position, direction);
            }
            p = default;
            if (b.Define == null)
            {
                return false;
            }
            FumoUnit.UFaction senderFaction = b.Sender == null ? FumoUnit.UFaction.Default : b.Sender.AssignedFaction;
            if (sweep.Sweeping && senderFaction.IsHostileWith(FumoUnit.UFaction.Player))
            {
                if (sweep.Loot > 0 && RNG.Byte255 < sweep.Loot)
                {
                    backBuffer.Add(b.Position);
                    Cancel(b.Position, b.VelocityDirection);
                }
                return false;
            }
            p = new Projectile
            {
                Sealable = b.Sealable,
                Sender = b.Sender,
                data = b.Define,
                _currentPosition = b.Position,
                PreviousPosition = b.Position,
                _regularVelocity = b.VelocityDirection,
                spawnTime = Time.time,
                animationOffsetSeconds = (1f / b.Define.animationSpeed) * (b.Define.animationSpreadPercent.RandomPositiveNegativeRange().Multiply(0.01f)),
                mods = b.Mods,
                SpeedMod = b.SpeedMod ?? 1f,
                IsValid = true,
                FlareColor = b.FlareColor,
                WhenOffscreen = null
            };
            ProjectileRunner.InjectProjectile(p);
            return true;
        }
    }
}