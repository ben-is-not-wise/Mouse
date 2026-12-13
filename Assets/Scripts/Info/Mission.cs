using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace HackedDesign
{
    [CreateAssetMenu(fileName = "Mission", menuName = "Mouse/Info/Mission")]
    public class Mission : ScriptableObject
    {
        public string id;
        public Person giver;
        public Corp target;
        public string description;
        public string location;
        public List<string> subtasks;
        public int reward;
        public MissionType type;
    }
}
