using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private sealed class WalkRail
    {
        internal readonly Path path;
        internal readonly List<Vector3> points = new();
        internal readonly List<float> metres = new();
        internal float Length => metres[^1];

        internal WalkRail(Path path, Stop[] stops)
        {
            this.path = path;
            Add(stops[path.from].position);
            foreach (Vector3 bend in path.bends) Add(bend);
            Add(stops[path.to].position);
        }

        private void Add(Vector3 point)
        {
            float distance = points.Count == 0 ? 0 : points.Count == path.portalSegment
                ? .43f : Vector3.Distance(points[^1], point);
            if (points.Count > 0 && distance < .001f) return;
            metres.Add(points.Count == 0 ? 0 : Length + distance);
            points.Add(point);
        }

        internal Vector3 Sample(float distance)
        {
            int skip = path.portalSegment;
            if (skip > 0 && distance >= metres[skip-1] && distance <= metres[skip])
                return points[distance < .5f * (metres[skip-1] + metres[skip]) ? skip-1 : skip];
            for (int i = 1; i < points.Count; i++)
                if (distance <= metres[i])
                    return Vector3.Lerp(points[i-1], points[i], Mathf.InverseLerp(metres[i-1], metres[i], distance));
            return points[^1];
        }

        internal int Endpoint(float distance) =>
            distance <= .001f ? path.from : distance >= Length - .001f ? path.to : -1;
    }

    private readonly struct WalkSpot
    {
        internal readonly int stop;
        internal readonly WalkRail rail;
        internal readonly float metres;

        internal WalkSpot(int stop)
        {
            this.stop = stop;
            rail = null;
            metres = 0;
        }

        internal WalkSpot(WalkRail rail, float metres)
        {
            stop = -1;
            this.rail = rail;
            this.metres = metres;
        }
    }

    private readonly struct WalkLeg
    {
        internal readonly WalkRail rail;
        internal readonly float start, end;

        internal WalkLeg(WalkRail rail, float start, float end)
        {
            this.rail = rail;
            this.start = start;
            this.end = end;
        }

        internal float Length => Mathf.Abs(end - start);
    }

    private sealed class WalkPlan
    {
        internal readonly List<WalkLeg> legs = new();
        internal float length;

        internal void Add(WalkRail rail, float start, float end)
        {
            var leg = new WalkLeg(rail, start, end);
            if (leg.Length < .002f) return;
            legs.Add(leg);
            length += leg.Length;
        }
    }

    private WalkRail[] walkRails;
    private WalkSpot cursor;

    private void ResetWalk()
    {
        if (walkRails == null)
        {
            walkRails = new WalkRail[paths.Length];
            for (int i = 0; i < paths.Length; i++)
                walkRails[i] = new WalkRail(paths[i], stops);
        }
        cursor = new WalkSpot(0);
        // The first serialized path can be a side trip (west bank, pond).
        int firstStop = Chapter switch { 0 => station, 1 => observation, 2 => PoetryLowTurn, _ => 1 };
        WalkRail entry = System.Array.Find(walkRails, r => OtherEnd(r.path, 0) == firstStop);
        Vector3 start = stops[0].position;
        Vector3 next = entry == null ? stops[firstStop].position
            : entry.path.from == 0 ? entry.points[1] : entry.points[^2];
        chicken.PlaceOnRoute(start, next - start);
    }

    // Ray hits distinguish walkways that overlap on screen when the island is rotated.
    private bool TryWalkToSurface(Vector2 screen)
    {
        if (viewRig.FishEyeActive || growingIsland || finished || chicken.IsOrbitDragging || crossingPool || ridingCloud) return false;
        // Repeated taps must not interrupt the last stride or reverse the flight.
        if (Chapter == 3 && moving && (cursor.rail?.path == caveStairPath || cursor.rail?.path == caveInnerPath)) return false;
        if (Chapter == 0 && AwaitingWaterfall && at != waterRearCrossing &&
            NearPointer(screen, waterRearCrossingDot.Position, .37f) &&
            RouteDotAt(View.WorldToScreenPoint(waterRearCrossingDot.Position)) == waterRearCrossing)
            return GoTo(waterRearCrossing);
        if (Chapter == 2 && TouchesCloud(screen)) return GoTo(CloudDestination);
        if (Chapter == 2 && (PondPassageHit(screen, false) || PondPassageHit(screen, true)))
            return GoTo(at == PoetryGallery ? PoetryGalleryTurn : PoetryGallery);
        if (!TryProjectWalkTarget(screen, out WalkSpot target)) return false;
        // A tap on the threshold finishes the last stride under the rock lip.
        if (Chapter == 1 && target.rail?.path.to == FishCaveMouth &&
            target.metres >= target.rail.Length - .45f) return GoTo(exit);
        if (Chapter == 3 && target.rail != null)
        {
            // Do not strand the walker halfway up a flight that can fade.
            if (target.rail.path == caveStairPath) return GoTo(at == CaveBend ? station : CaveBend);
            if (target.rail.path == caveInnerPath) return GoTo(at == exit ? CaveBend : exit);
        }
        if (Chapter == 2)
        {
            if (target.rail?.path.to == exit && PoetryExitOpen) return GoTo(exit);
            if (target.stop == RearMouth || target.rail?.path.to is RearMouth or RearCave)
                return GoTo(at is RearCave or RearMouth ? RearFoot : PoetryExitOpen ? RearCave : RearMouth);
            if (target.rail?.path.to == PoetryGallery || target.stop == PoetryGallery)
                return GoTo(at == PoetryGallery ? PoetryGalleryTurn : PoetryGallery);
            // Complete the crossing so a tap cannot leave the walker hidden inside rock.
            if (at == PoetryEastTerrace && target.stop == PoetryEastTerrace)
                return GoTo(PoetryLowTurn);
            if (target.rail?.path.to == PoetryEastTerrace)
            {
                bool returning = at == PoetryEastTerrace || cursor.rail == target.rail &&
                    cursor.metres > target.rail.Length * .5f;
                return GoTo(returning ? PoetryLowTurn : PoetryEastTerrace);
            }
        }
        return BeginWalk(PlanWalk(target));
    }

    private bool TryProjectWalkTarget(Vector2 screen, out WalkSpot target)
    {
        target = default;
        if (!View.pixelRect.Contains(screen)) return false;
        Ray ray = View.ScreenPointToRay(screen);
        bool hitScene = Physics.Raycast(ray, out RaycastHit hit, View.farClipPlane,
            1 | (1 << 4), QueryTriggerInteraction.Ignore);
        bool hitGround = hitScene && hit.collider.gameObject.layer == 0;
        bool[] reachable = ReachableStops();
        float pixelsPerMetre = View.pixelHeight / (2 * View.orthographicSize);
        float best = float.PositiveInfinity;
        foreach (WalkRail rail in walkRails)
        {
            if (rail.path == cloudRail || !Passable(rail.path) || !reachable[rail.path.from]) continue;
            bool raised = rail.path.onMechanism;
            if (!hitGround && !raised) continue;
            float radius = Mathf.Max(8, pixelsPerMetre * (raised ? .36f : .62f));

            Vector3 first = View.WorldToScreenPoint(rail.points[0]);
            for (int i = 1; i < rail.points.Count; i++)
            {
                Vector3 second = View.WorldToScreenPoint(rail.points[i]);
                Vector2 segment = (Vector2)(second - first);
                float projection = Vector2.Dot(screen - (Vector2)first, segment) / Mathf.Max(.001f, segment.sqrMagnitude);
                float t = Mathf.Clamp01(projection);
                Vector2 projected = (Vector2)first + segment * t;
                first = second;

                float onScreen = (screen - projected).magnitude / radius;
                if (onScreen > 1) continue;

                Vector3 point = Vector3.Lerp(rail.points[i - 1], rail.points[i], t);
                float pointDepth = Vector3.Dot(point - ray.origin, ray.direction);
                if (pointDepth < 0 || hitScene && pointDepth > hit.distance + .40f) continue;

                float score = onScreen;
                if (!raised)
                {
                    Vector3 offset = point - hit.point;
                    float across = new Vector2(offset.x, offset.z).magnitude;
                    if (across > .67f || Mathf.Abs(offset.y) > .39f) continue;
                    score += across * .40f + Mathf.Abs(offset.y) * .76f;
                }

                if (score >= best) continue;
                best = score;
                float distance = Mathf.Lerp(rail.metres[i-1], rail.metres[i], t);
                target = distance < .24f && distance < rail.Length * .5f ? new WalkSpot(rail.path.from) :
                    rail.Length - distance < .24f ? new WalkSpot(rail.path.to) : new WalkSpot(rail, distance);
            }
        }

        return !float.IsPositiveInfinity(best);
    }

    private bool[] ReachableStops()
    {
        var reachable = new bool[stops.Length];
        var visit = new Queue<int>();
        int origin = cursor.stop >= 0 ? cursor.stop : cursor.rail.path.from;
        reachable[origin] = true;
        visit.Enqueue(origin);
        while (visit.Count > 0)
        {
            int node = visit.Dequeue();
            foreach (Path path in paths)
            {
                int next = OtherEnd(path, node);
                if (next < 0 || reachable[next] || !Passable(path)) continue;
                reachable[next] = true;
                visit.Enqueue(next);
            }
        }
        return reachable;
    }

    // A midway cursor can leave its rail in either direction, or stay on it for a nearby destination.
    private WalkPlan PlanWalk(WalkSpot target)
    {
        if (target.rail != null && !Passable(target.rail.path)) return null;
        WalkPlan best = null;
        if (cursor.rail != null && cursor.rail == target.rail)
        {
            best = new WalkPlan();
            best.Add(cursor.rail, cursor.metres, target.metres);
        }

        int starts = cursor.rail == null ? 1 : 2;
        int ends = target.rail == null ? 1 : 2;
        for (int origin = 0; origin < starts; origin++)
        for (int destination = 0; destination < ends; destination++)
        {
            int from = cursor.rail == null ? cursor.stop : origin == 0 ? cursor.rail.path.from : cursor.rail.path.to;
            int to = target.rail == null ? target.stop : destination == 0 ? target.rail.path.from : target.rail.path.to;
            List<WalkRail> rails = ShortestRoute(from, to);
            if (rails == null) continue;
            var plan = new WalkPlan();
            if (cursor.rail != null)
                plan.Add(cursor.rail, cursor.metres, origin == 0 ? 0 : cursor.rail.Length);
            int node = from;
            foreach (WalkRail rail in rails)
            {
                bool forward = rail.path.from == node;
                plan.Add(rail, forward ? 0 : rail.Length, forward ? rail.Length : 0);
                node = OtherEnd(rail.path, node);
            }
            if (target.rail != null)
                plan.Add(target.rail, destination == 0 ? 0 : target.rail.Length, target.metres);
            if (best == null || plan.length < best.length) best = plan;
        }
        return best;
    }

    private List<WalkRail> ShortestRoute(int from, int to)
    {
        var itinerary = new List<WalkRail>();
        if (from == to) return itinerary;
        var visited = new bool[stops.Length];
        var distance = new float[stops.Length];
        var previous = new WalkRail[stops.Length];
        for (int i = 0; i < distance.Length; i++) distance[i] = float.PositiveInfinity;
        distance[from] = 0;
        while (true)
        {
            int node = -1;
            float shortest = float.PositiveInfinity;
            for (int i = 0; i < distance.Length; i++)
            {
                if (visited[i] || distance[i] >= shortest) continue;
                shortest = distance[i];
                node = i;
            }
            if (node < 0) return null;
            if (node == to) break;
            visited[node] = true;
            foreach (WalkRail rail in walkRails)
            {
                int next = OtherEnd(rail.path, node);
                if (next < 0 || !Passable(rail.path) || distance[next] <= shortest + rail.Length) continue;
                distance[next] = shortest + rail.Length;
                previous[next] = rail;
            }
        }
        for (int node = to; node != from;)
        {
            WalkRail rail = previous[node];
            itinerary.Add(rail);
            node = OtherEnd(rail.path, node);
        }
        itinerary.Reverse();
        return itinerary;
    }

    private List<Path> FindPath(int destination)
    {
        WalkPlan plan = PlanWalk(new WalkSpot(destination));
        if (plan == null) return null;
        var route = new List<Path>(plan.legs.Count);
        foreach (WalkLeg leg in plan.legs) route.Add(leg.rail.path);
        return route;
    }

    private bool BeginWalk(WalkPlan plan)
    {
        if (growingIsland || crossingPool || ridingCloud || plan == null || (plan.legs.Count == 0 && !moving)) return false;
        if (viewRig.FishEyeActive) ReturnToBank();
        if (travel != null) StopCoroutine(travel);
        if (plan.legs.Count == 0)
        {
            Vector3 point = cursor.rail != null
                ? WalkFloor(cursor.rail.Sample(cursor.metres), cursor.rail.path.onMechanism)
                : stops[cursor.stop].position;
            chicken.PlaceOnRoute(point);
            if (cursor.rail != null)
            {
                int endpoint = cursor.rail.Endpoint(cursor.metres);
                if (endpoint >= 0)
                {
                    cursor = new WalkSpot(endpoint);
                    ArriveAt(endpoint);
                }
            }
            moving = false;
            travel = null;
            return true;
        }
        travel = StartCoroutine(FollowWalk(plan));
        return true;
    }

    private IEnumerator FollowWalk(WalkPlan plan)
    {
        moving = true;
        yield return null;
        Vector3 floor = chicken.transform.position;
        foreach (WalkLeg leg in plan.legs)
        {
            // Arrival at the spring can break the next planned leg while the player is walking.
            if (Chapter == 0)
            {
                while (unveilingWater) yield return null;
                if (!Passable(leg.rail.path)) break;
            }
            if (Chapter == 2) FramePoetryWalk(leg);
            if (Chapter == 3) FrameCaveWalk(leg);
            bool mechanism = leg.rail.path.onMechanism;
            float distance = leg.start;
            if (leg.rail.path == cloudRail || leg.rail.path.portalSegment != 0)
            {
                at = -1;
                if (leg.rail.path == cloudRail) yield return RideCloud(leg);
                else yield return WalkPoolPassage(leg);
                floor = leg.rail.Sample(leg.end);
                distance = leg.end;
            }
            while (distance != leg.end)
            {
                float next = Mathf.MoveTowards(distance, leg.end, Time.deltaTime * (verify && !filming ? 15f : 2.45f));
                Vector3 nextFloor = WalkFloor(leg.rail.Sample(next), mechanism);
                if (!chicken.TryStepOnRoute(nextFloor, Time.deltaTime))
                {
                    yield return null;
                    continue;
                }
                at = -1;
                cursor = new WalkSpot(leg.rail, next);
                floor = nextFloor;
                distance = next;
                // Wait even on the last stride, before an arrival can open
                // a dialogue, enter the fish camera or trigger a scene change.
                do { yield return null; } while (ShowingRice);
            }

            int endpoint = leg.rail.Endpoint(distance);
            if (endpoint < 0) continue;
            cursor = new WalkSpot(endpoint);
            ArriveAt(endpoint);
            if (growingIsland)
            {
                chicken.PlaceOnRoute(floor);
                while (growingIsland) yield return null;
            }
        }
        chicken.PlaceOnRoute(floor);
        moving = false;
        travel = null;
    }

    private Vector3 WalkFloor(Vector3 point, bool onMechanism)
    {
        if (onMechanism) return point;
        bool supported = Chapter == 2 ? PoetrySupport(point, out RaycastHit floor) :
            Physics.Raycast(point + Vector3.up * .19f, Vector3.down, out floor, .39f, 1) && floor.normal.y > .60f;
        if (stonework && stonework.TryTreadHeight(point, out float tread))
            point.y = supported ? Mathf.Max(tread, floor.point.y) : tread;
        else if (supported)
            point.y = floor.point.y;
        return point;
    }

    private int StopInDirection(Vector2 direction)
    {
        Vector2 source = View.WorldToScreenPoint(chicken.transform.position);
        int target = -1;
        float best = .25f;

        foreach (WalkRail rail in walkRails)
        {
            if (!Passable(rail.path)) continue;
            for (int side = 0; side < 2; side++)
            {
                int junction = side == 0 ? rail.path.from : rail.path.to;
                int opposite = side == 0 ? rail.path.to : rail.path.from;
                bool midway = cursor.rail == rail;
                if (!midway && cursor.stop != junction) continue;
                float distance = midway ? cursor.metres : side == 0 ? 0 : rail.Length;
                // The front and rear routes share the first few steps near the water keeper.
                // Compare the visible destinations rather than the shared tangent.
                Vector3 point = Chapter == 0 && at == stamp && TerraceOpen && !midway
                    ? stops[opposite].position : rail.Sample(distance + (side == 0 ? .46f : -.46f));
                Vector2 delta = (Vector2)View.WorldToScreenPoint(point) - source;
                float fit = Vector2.Dot(direction.normalized, delta.normalized);
                if (fit <= best) continue;
                best = fit;
                target = opposite;
            }
        }
        return target;
    }
}
