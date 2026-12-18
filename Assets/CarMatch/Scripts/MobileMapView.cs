using UnityEngine;
using UnityEngine.InputSystem;

namespace CarMatch
{
    // View gestures only. A drag never submits a move.
    public sealed class MobileMapView
    {
        private Camera camera;
        private Vector3 origin;
        private Vector2 pan;
        private float baseSize, halfWidth, halfHeight;
        private bool tracking, dragged, suppressTouch;
        private Vector2 down, last, pinchCentre;
        private float pinchDistance;
        // Locked at 100% (whole map in view): no pinch, wheel or button zoom.
        public float Zoom => 1f;

        public void Reset()
        {
            pan=Vector2.zero;
            CancelGesture();
        }

        public void CancelGesture()
        {
            tracking=false; dragged=false; suppressTouch=false; pinchDistance=0;
        }

        public void Configure(Camera target,Transform board,int width,int height,float cell)
        {
            camera=target;
            camera.orthographic=true;
            camera.nearClipPlane=.05f; camera.farClipPlane=500;
            Quaternion rotation=board.rotation*Quaternion.Euler(-18,0,0);
            camera.transform.SetPositionAndRotation(board.position-rotation*Vector3.forward*30,rotation);
            origin=camera.transform.position;
            halfWidth=Mathf.Max(1.8f,width*.5f+.16f)*cell;
            halfHeight=(height*.5f+.35f)*cell;
            float aspect=Mathf.Max(.1f,camera.pixelWidth/(float)Mathf.Max(1,camera.pixelHeight));
            baseSize=Mathf.Max(halfHeight,halfWidth/aspect);
            Apply();
        }

        public void ChangeZoom(float multiplier)
        {
            Apply();
        }

        public void Overview()
        {
            pan=Vector2.zero;Apply();
        }

        private void Apply()
        {
            if(camera==null) return;
            camera.orthographicSize=baseSize/Zoom;
            float aspect=camera.pixelWidth/(float)Mathf.Max(1,camera.pixelHeight);
            pan.x=Mathf.Clamp(pan.x,-Mathf.Max(0,halfWidth-camera.orthographicSize*aspect),Mathf.Max(0,halfWidth-camera.orthographicSize*aspect));
            pan.y=Mathf.Clamp(pan.y,-Mathf.Max(0,halfHeight-camera.orthographicSize),Mathf.Max(0,halfHeight-camera.orthographicSize));
            camera.transform.position=origin+camera.transform.right*pan.x+camera.transform.up*pan.y;
        }

        private void Drag(Vector2 delta)
        {
            if(camera==null) return;
            float units=2*camera.orthographicSize/Mathf.Max(1,camera.pixelHeight);
            pan-=delta*units;Apply();
        }

        public bool ReadTap(out Vector2 position)
        {
            position=default;
            if(camera==null)return false;
            var touch=Touchscreen.current;
            if(touch!=null)
            {
                int active=0;Vector2 first=default,second=default;
                foreach(var finger in touch.touches)
                {
                    if(!finger.press.isPressed) continue;
                    if(active==0)first=finger.position.ReadValue();
                    if(active==1)second=finger.position.ReadValue();
                    active++;
                }
                if(active>=2)
                {
                    tracking=false;suppressTouch=true;
                    var centre=(first+second)*.5f;
                    float distance=Vector2.Distance(first,second);
                    if(camera.pixelRect.Contains(first) && camera.pixelRect.Contains(second))
                    {
                        pinchDistance=distance;pinchCentre=centre;
                    }
                    else pinchDistance=0;
                    return false;
                }
                if(suppressTouch)
                {
                    if(active==0) {suppressTouch=false;pinchDistance=0;}
                    return false;
                }
                var primary=touch.primaryTouch;
                if(primary.press.isPressed || primary.press.wasReleasedThisFrame || primary.press.wasPressedThisFrame)
                    return Pointer(primary.position.ReadValue(),primary.press.wasPressedThisFrame,
                        primary.press.isPressed,primary.press.wasReleasedThisFrame,out position);
            }
            var mouse=Mouse.current;
            if(mouse==null)return false;
            Vector2 point=mouse.position.ReadValue();
            return Pointer(point,mouse.leftButton.wasPressedThisFrame,mouse.leftButton.isPressed,
                mouse.leftButton.wasReleasedThisFrame,out position);
        }

        private bool Pointer(Vector2 point,bool pressed,bool held,bool released,out Vector2 tap)
        {
            tap=default;
            if(pressed)
            {
                tracking=camera.pixelRect.Contains(point);
                dragged=false;down=last=point;
            }
            if(!tracking)return false;
            if(held)
            {
                if(Vector2.Distance(point,down)>10*FleetHud.Scale)dragged=true;
                if(dragged)Drag(point-last);
                last=point;
            }
            if(released)
            {
                tracking=false;
                if(!dragged && Vector2.Distance(point,down)<=10*FleetHud.Scale && camera.pixelRect.Contains(point))
                {tap=point;return true;}
            }
            return false;
        }
    }
}
