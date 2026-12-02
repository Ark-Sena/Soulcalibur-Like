using System;
using UnityEngine;

// Données originales du costume A : pas de normalisation ni de matrice de liaison estimée.
public sealed class MitsurugiNativeData : ScriptableObject
{
    [Serializable]
    public struct Bone
    {
        public string name;
        public int parent;
        public Matrix4x4 restLocal;
        public Matrix4x4 nativeToBone;
        public Matrix4x4 boneToNative;
    }

    [Serializable]
    public struct Influence
    {
        public int bone;
        public Vector3 position;
        public float weight;
        public Vector3 normal;
    }

    [Serializable]
    public struct Vertex
    {
        public int source;
        public int bone;
        public Vector3 position;
        // Pièces rigides : octets signés GX / 64. Garder leur amplitude pour les reflets.
        public Vector3 normal;
    }

    [Serializable]
    public struct LocalPose
    {
        public int bone;
        public Vector3 position;
        public Quaternion rotation;
        public Matrix4x4 nativeLocal;
    }

    [Serializable]
    public struct FaceBone
    {
        public int bone;
        public int parent;
        public bool useGaze;
        public Matrix4x4 restLocal;
        public Matrix4x4 expressionLocal;
    }

    [Serializable]
    public struct HelperBone
    {
        public int bone;
        public int parent;
        public int referenceParent;
        public int reference;
        public float mix;
        public Vector3 translation;
        public Quaternion localRest;
        public Quaternion referenceRest;
    }

    [Serializable]
    public struct AuxiliaryBone
    {
        public int bone, parent, kind, referenceParent, reference, axis, target;
        public float gain;
        public Vector3 translation, targetPoint;
        public Quaternion localRest, referenceRest;
    }

    [Serializable]
    public struct SwingBone
    {
        public int bone, parent, force;
        public Vector3 translation;
        public Quaternion rest;
        public float length, acceleration, damping;
        public bool applyImpulse;
        public Vector2 yLimits, zLimits;
        public int[] collisions, neighbors;
        public float[] neighborLengths;
        public int follows;
    }

    [Serializable]
    public struct BodyCollider
    {
        public int bone, parent;
        public Vector3 translation, halfExtents;
        public Quaternion rotation;
    }

    [Serializable]
    public struct SwingGroup
    {
        public int[] bones;
    }

    public Mesh mesh;
    public Material[] materials;
    [HideInInspector] public Bone[] bones;
    [HideInInspector] public int[] offsets;
    [HideInInspector] public Influence[] influences;
    [HideInInspector] public Vertex[] vertices;
    [HideInInspector] public LocalPose[] grip;
    [HideInInspector] public LocalPose[] hitGrip;
    [HideInInspector] public Matrix4x4 modelFromNative;
    [HideInInspector] public FaceBone[] face;
    [HideInInspector] public HelperBone[] helpers;
    [HideInInspector] public AuxiliaryBone[] auxiliary;
    [HideInInspector] public SwingBone[] swing;
    [HideInInspector] public SwingGroup[] swingGroups;
    [HideInInspector] public BodyCollider[] bodyColliders;
}
