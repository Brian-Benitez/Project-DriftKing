using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UnityCarControllers : MonoBehaviour
{
    [Header("[Car Moving properties]")]
    public bool IsAccelerating = false;
    public float CurrentCarSpeed = 5f;
    public float MaxCarSpeed;
    public float CarAcceleratingRate = 1.5f;
    public float CarDeacceleratingRate = 5f;
    private float ForwardSpeed;
    [Header("[Transmission info]")]
    public float CurrentRpm;
    public float MaxRpm;
    public int CurrentGear = 1;
    public float MinSpeedForGearOne = 5f;
    public float MaxSpeedForGearOne = 8f;
    [Header("[Car braking properties]")]
    public bool IsBraking = false;
    public float BrakingPower = 3f;
    [Header("[Car reverse properties]")]
    public bool IsReversing = false;
    public float ReverseSpeed = 10f;
    [Header("[Steering properties]")]
    public float DynamicsteeringRange = 30f;//changes if player pressing space bar
    public float steeringRangeAtMaxSpeed;
    private float DefaultSteeringRangeAtMaxSpeed = 10f;
    private float DriftSteeringRangeAtMaxSpeed = 40f;
    float centreOfGravityOffset = -1f;
    float vInput;
    float hInput;
    [Header("[Wheels]")]
    public WheelSettingTest[] wheels;
    public Vector3 XRotationWheels;
    public Vector3 XReverseRotationWheels;
    private Rigidbody rigidBody;
    [Header("Scripts")]
    public CurrentGearUI CurrentGearUIRef;

    // Start is called before the first frame update
    void Start()
    {
        rigidBody = GetComponent<Rigidbody>();
        MaxCarSpeed = MaxSpeedForGearOne;
        
        // Adjust center of mass to improve stability and prevent rolling
        Vector3 centerOfMass = rigidBody.centerOfMass;
        centerOfMass.y += centreOfGravityOffset;
        rigidBody.centerOfMass = centerOfMass;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.lockState = CursorLockMode.Confined;
        Cursor.visible = false;

    }


    private void Update()
    {
        // Get player input for acceleration and steering
        vInput = Input.GetAxis("Vertical"); // Forward/backward input
        hInput = Input.GetAxis("Horizontal"); // Steering input

        CarMovement();
        Transmission();
        DriftingController();
       
        foreach(var wheel in wheels)//rotate wheels when steering
        {
            if(wheel.Steerable)
            {
                wheel.steerAngle = DynamicsteeringRange * hInput;
                wheel.CurrentWheelCollider.transform.localEulerAngles = new Vector3(0f, hInput * DynamicsteeringRange, 0f);//rotate the parent object
            }
 
            if(IsAccelerating)//rotate the child object
                wheel.gameObject.transform.Rotate(CurrentCarSpeed * Time.deltaTime * XRotationWheels);

            if (IsReversing)
                wheel.gameObject.transform.Rotate(CurrentCarSpeed * Time.deltaTime * XReverseRotationWheels);
        }

 
    }
    // FixedUpdate is called at a fixed time interval 
    void FixedUpdate()
    {
        // Calculate current speed along the car's forward axis
        ForwardSpeed = Vector3.Dot(transform.forward, rigidBody.velocity);
        float speedFactor = Mathf.InverseLerp(0, CurrentCarSpeed, Mathf.Abs(ForwardSpeed)); // Normalized speed factor
        // Reduce motor torque and steering at high speeds for better handling
        //float currentMotorTorque = Mathf.Lerp(motorTorque, 0, speedFactor);//build up to this var
        float currentSteerRange = Mathf.Lerp(DynamicsteeringRange, DefaultSteeringRangeAtMaxSpeed, speedFactor);

        bool isMovingForward = ForwardSpeed > 0f ? true : false;

        foreach (var wheel in wheels)
        {
            // Apply steering to wheels that support steering
            if (wheel.Steerable)
            {
                wheel.CurrentWheelCollider.steerAngle = hInput * currentSteerRange;
            }

            if (isMovingForward && IsAccelerating)
            {
                // Apply torque to motorized wheels
                if (wheel.Motorized)
                {
                    wheel.CurrentWheelCollider.motorTorque = vInput * CurrentCarSpeed;
                }   
                // Release brakes when accelerating
                wheel.CurrentWheelCollider.brakeTorque = 0f;
            }
            else if(IsBraking)
            {
                if (wheel.CurrentWheelCollider.motorTorque > 0f)
                    BrakeCar();//wheel.CurrentWheelCollider.motorTorque -= BrakingPower * Time.deltaTime;
                else
                    wheel.CurrentWheelCollider.motorTorque = 0f;
            }
            else
            {
                // Apply brakes when coasting
                if (wheel.CurrentWheelCollider.motorTorque > 0f)
                    wheel.CurrentWheelCollider.motorTorque -= CarDeacceleratingRate * Time.deltaTime;
                else
                    wheel.CurrentWheelCollider.motorTorque = 0f;

                //wheel.CurrentWheelCollider.brakeTorque = Mathf.Abs(vInput) * brakeTorque;
            }

            if(IsReversing)
            {
                // Apply torque to motorized wheels
                if (wheel.Motorized)
                {
                    wheel.CurrentWheelCollider.motorTorque = vInput * ReverseSpeed;//reverse speed
                }
                // Release brakes when accelerating
                wheel.CurrentWheelCollider.brakeTorque = 0f;
            }
          
        }
    }
    /// <summary>
    /// Controls Forward/Brake movement and RPM's
    /// </summary>
    void CarMovement()
    {
        if (Input.GetKey(KeyCode.W))
        {
            IsAccelerating = true;

            if (CurrentCarSpeed >= MaxCarSpeed)//max speed stuff
                CurrentCarSpeed = MaxCarSpeed;
            else
                CurrentCarSpeed += CarAcceleratingRate * Time.deltaTime;

            if (CurrentRpm >= MaxRpm)//Max rpm stuff
                CurrentRpm = MaxRpm;
            else
                CurrentRpm += CarAcceleratingRate * Time.deltaTime;
        }
        else if (Input.GetKey(KeyCode.S))
        {
            if (CurrentCarSpeed <= 5f)
                IsReversing = true;
            else
            {
                IsBraking = true;
                CurrentCarSpeed -= CarDeacceleratingRate * Time.deltaTime;
                CurrentRpm -= CarDeacceleratingRate * Time.deltaTime;
                BrakeCar();
            }

        }
        else
        {
            IsAccelerating = false;
            IsReversing = false;
            IsBraking = false;

            if (CurrentRpm < 0f)
                CurrentRpm = 0f;
            else
                CurrentRpm -= CarDeacceleratingRate * Time.deltaTime;

            if (CurrentCarSpeed <= MinSpeedForGearOne)
                CurrentCarSpeed = MinSpeedForGearOne;
            else
                CurrentCarSpeed -= CarDeacceleratingRate * Time.deltaTime;
        }
    }
    /// <summary>
    /// changes max speed depending on RPMs.
    /// </summary>
    void Transmission()
    {
        if(IsAccelerating)
        {
            if (CurrentCarSpeed >= MaxCarSpeed)
            {
                if (CurrentRpm >= 3f && CurrentGear == 1)
                {
                    CurrentRpm = 0;
                    CurrentGear = 2;
                    MaxCarSpeed = 12f;
                    MaxRpm = 4f;
                    CarAcceleratingRate = 1.3f;
                    DynamicsteeringRange = 3f;
                    Debug.Log("switched to 2 gear");
                }
                if (CurrentRpm >= 4f && CurrentGear == 2)
                {
                    CurrentRpm = 0;
                    CurrentGear = 3;
                    MaxCarSpeed = 16f;
                    CarAcceleratingRate = 1.1f;
                    DynamicsteeringRange = 2f;
                    Debug.Log("switched to 3 gear");
                }
                if (CurrentRpm >= 4f && CurrentGear == 3)
                {
                    CurrentRpm = 0;
                    CurrentGear = 4;
                    MaxCarSpeed = 20f;
                    CarAcceleratingRate = 0.8f;
                    DynamicsteeringRange = 1f;
                    Debug.Log("switch to 4 gear");
                }
                if (CurrentRpm >= 4f && CurrentGear == 4)
                {
                    CurrentRpm = 0;
                    CurrentGear = 5;
                    MaxCarSpeed = 25f;
                    CarAcceleratingRate = 0.7f;
                    DynamicsteeringRange = 0.25f;
                    Debug.Log("switch to 5 gear");
                }
            }
            CurrentGearUIRef.SetGearNumberUI();
        }
        else
        {
            if (CurrentRpm <= 2f)
            {
                if(CurrentGear == 2)
                {
                    CurrentRpm = 4f;
                    CurrentGear = 1;
                    CarAcceleratingRate = 1.5f;
                    DynamicsteeringRange = 3f;
                    Debug.Log("downshift to gear 1");
                }
                if(CurrentGear == 3)
                {
                    CurrentRpm = 4f;
                    CurrentGear = 2;
                    CarAcceleratingRate = 1.1f;
                    DynamicsteeringRange = 2f;
                    Debug.Log("downshift to gear 2");
                }
                if (CurrentGear == 4)
                {
                    CurrentRpm = 4f;
                    CurrentGear = 3;
                    CarAcceleratingRate = 0.7f;
                    DynamicsteeringRange = 1f;
                    Debug.Log("downshift to gear 3");
                }
                if (CurrentGear == 5)
                {
                    CurrentRpm = 4f;
                    CurrentGear = 4;
                    CarAcceleratingRate = 0.7f;
                    DynamicsteeringRange = 0.25f;
                    Debug.Log("downshift to gear 4");
                }
            }
        } 
    }

    void BrakeCar()
    {
        foreach(var wheel in wheels)
        {
            wheel.CurrentWheelCollider.brakeTorque = BrakingPower;
        }
    }
    /// <summary>
    /// Controls how quick car steers for drifting
    /// </summary>
    void DriftingController()
    {
        if (Input.GetKey(KeyCode.Space))
        {
            foreach (var wheel in wheels)
            {
                if (wheel.Motorized)
                {
                    WheelFrictionCurve frictionCurve = wheel.CurrentWheelCollider.forwardFriction;
                    frictionCurve.stiffness = 1f;
                    wheel.CurrentWheelCollider.forwardFriction = frictionCurve;

                    WheelFrictionCurve sidewayFrictionCurve = wheel.CurrentWheelCollider.sidewaysFriction; 
                    sidewayFrictionCurve.stiffness = 1f;
                    wheel.CurrentWheelCollider.sidewaysFriction = sidewayFrictionCurve;
                }
            }
        }
        else
        {
            foreach (var wheel in wheels)
            {
                if (wheel.Motorized)
                {
                    WheelFrictionCurve frictionCurve = wheel.CurrentWheelCollider.forwardFriction;
                    frictionCurve.stiffness = 10f;
                    wheel.CurrentWheelCollider.forwardFriction = frictionCurve;

                    WheelFrictionCurve sidewayFrictionCurve = wheel.CurrentWheelCollider.sidewaysFriction;
                    sidewayFrictionCurve.stiffness = 10f;
                    wheel.CurrentWheelCollider.sidewaysFriction = sidewayFrictionCurve;
                }
            }
        }
    }
}
