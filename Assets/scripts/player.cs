using DG.Tweening;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using Debug = System.Diagnostics.Debug;
using Random = UnityEngine.Random;

public class Player : MonoBehaviour
{//物躰的跳躍力度和最大距离
    private float _force = 4;
    private float _maxDistance=2;
    //第一個盒子
    [FormerlySerializedAs("Stage")] public GameObject stage;
    //生成後續盒子倉庫
    [FormerlySerializedAs("BoxTempLate")] public GameObject[] boxTempLates;
    //分數
    [FormerlySerializedAs("ScoreText")] public TMP_Text scoreText;
    [FormerlySerializedAs("ScoreText")] public TMP_Text finalScoreText;
    //粒子特效
    [FormerlySerializedAs("Particle")] public GameObject particle;
    //角色的頭髮和身體
    [FormerlySerializedAs("Head")] public GameObject head;
    [FormerlySerializedAs("Body")] public GameObject body;
    //遊戲結束的文字
    [FormerlySerializedAs("GameOver")] public GameObject gameOver;
    //重新開始按鈕
    [FormerlySerializedAs("RestartButton")] public Button restartButton;
    public AudioSource audioSource;
    
    //音效
    public AudioClip jumpSound;

    [FormerlySerializedAs("AddForceAudio")] public AudioClip addForceAudio;

    [FormerlySerializedAs("StarAudio")] public AudioClip starAudio;
    [FormerlySerializedAs("FallAudio")] public AudioClip fallAudio;
    public Canvas canvas;

    //角色的Rigidbody
    [FormerlySerializedAs("Rig")] public Rigidbody rig;
    //開始加力的時間
    private float _startAddForceTime;
    //記錄當前的盒子
    private GameObject _currentStage;
    //相機的相對位置
    private Vector3 _cameraRelativePosition;
    //本局的分數統計
    [FormerlySerializedAs("Score")] public int score;
    //盒子生成的方向
    Vector3[] _directions = new Vector3[] {new Vector3(0,0,1),new Vector3(1,0,0) };
    //是否可以輸入,限制當前能否控制角色
    private bool _enableInput=true;
    //盒子的初始位置和大小
    private Vector3 _stageInitPos;
    private Vector3 _stageInitScale;
    //上次獎勵的分數
    private int _lastScore;
    private Transform _nextStage;

    private AudioSource _audioSource;

    // Start is called before the first frame update
    void Start()
    {
        _audioSource = GetComponent<AudioSource>();
        //初始盒子
        _currentStage = stage;
        //相機和角色的相對位置
        Debug.Assert(Camera.main != null, "Camera.main != null");
        _cameraRelativePosition = Camera.main.transform.position - transform.position;
       //初始位置
        _stageInitPos = stage.transform.localPosition;
        //設置初始大小
        _stageInitScale= stage.transform.localScale;
        //重新開始按鈕，點擊後重新加載遊戲場景
        restartButton.onClick.AddListener(() => { SceneManager.LoadScene(0); });
        //剛體重心
        rig.centerOfMass=Vector3.zero;
        SpawnStage();//生成出舞臺
        PlayAudio(starAudio);
    }
private void SpawnStage()
{
    GameObject perfab = boxTempLates[Random.Range(0, boxTempLates.Length)];//隨機取舞臺
    _nextStage = GameObject.Instantiate(perfab).transform;//設置下一個舞臺
    _nextStage.position=_currentStage.transform.position+_directions[Random.Range(0, _directions.Length)]*Random.Range(2f,_maxDistance);//下一個舞臺隨機出現的方向
    var randomScale = Random.Range(0.5f, 1);//隨機縮放
    _nextStage.transform.localScale = new Vector3(randomScale,0.5f,randomScale);
    //隨機顔色
    _nextStage.GetComponent<Renderer>().material.color = new Color(Random.Range(0f,1f),Random.Range(0f,1f),Random.Range(0f,1f),1);
}

// Update is called once per frame
    void Update()
    {
        rig.WakeUp();//避免刚体自动休眠
        if (_enableInput)
        {
            if (Input.GetMouseButtonDown(0))
            {
                PlayAudio(addForceAudio);
                //记录时间帧
                _startAddForceTime=Time.time;
                //开启控制器
                particle.SetActive(true);
                
            }

            if (Input.GetMouseButton(0))
            {
                if (_currentStage.transform.localScale.y > 0.4f)
                {
                    //身体随每帧变小调整缩放
                    body.transform.localScale+=new Vector3(1.5f,-1f,1.5f) * (0.05f * Time.deltaTime);
                    //头部调整下降
                    head.transform.localPosition+=new Vector3(0f,-1f,0f) * (0.1f * Time.deltaTime);
                    //盒子调整缩放和位置
                    _currentStage.transform.localScale+=new Vector3(0f,-1f,0f) * (0.15f * Time.deltaTime);
                    _currentStage.transform.localPosition+=new Vector3(0f,-1f,0f) * (0.15f * Time.deltaTime);
                    
                }
            }

            if (Input.GetMouseButtonUp(0))
            {
                //给力一个上限（通过用时间帧来设置加力的时间来设置的）
                _audioSource.Stop();
                var elapse=Time.time - _startAddForceTime;
                if (elapse > 1)
                {
                    elapse = 1;
                }
                //关闭粒子特效
                particle.SetActive(false);
                //起跳
                OnJump(elapse);
                //恢复人物状态
                body.transform.DOScale(0.1f, 0.2f);
                head.transform.DOLocalMoveY(0.29f, 0.2f);
                //恢复盒子状态
                _currentStage.transform.DOLocalMoveY(_stageInitPos.y, 0.4f);
                _currentStage.transform.DOScale(_stageInitScale, 0.4f);
            }
        }
    }

    private void OnJump(float elapse)
    {
        _enableInput = false;
        //调整跳跃方向
        Vector3 jumpDirection = (_nextStage.position - transform.position).normalized;
        jumpDirection.y = 0;
        //设置对刚体的力度
        rig.AddForce(new Vector3(0,5f,0)+jumpDirection * (elapse * _force),ForceMode.Impulse);
        //旋转物体
        if (jumpDirection.x == 1)
        {
         transform.DOLocalRotate(new Vector3(0,0,-360),0.6f,RotateMode.LocalAxisAdd);   
        }
        else
        {
            transform.DOLocalRotate(new Vector3(-360,0,0),0.6f,RotateMode.LocalAxisAdd); 
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        rig.Sleep();
        if (gameOver.activeInHierarchy)
        {
            return;
        }

        if (!collision.transform.CompareTag("Stage"))
        {
            PlayerDie();
            return;
        }

        Transform rolesPos = collision.transform.Find("RolesPos");
        rolesPos.position=transform.position;
        if (rolesPos.localPosition.x < 0.5f && rolesPos.localPosition.x > -0.5f)
        {
            if ( rolesPos.localPosition.z <0.5f && rolesPos.localPosition.z > -0.5f)
            {
                if (_currentStage != collision.gameObject)
                {
                    _currentStage=collision.gameObject;
                   //添加分数
                   AddScore();
                    //生成新的舞台
                    SpawnStage();
                    //移动相机
                    MoveCamera();
                    //重新允许用户输入
                    _enableInput = true;
                    //播放音效
                    PlayAudio(jumpSound);
                }
                else
                {
                    _enableInput = true;
                }
            }
            else
            {
                PlayerDie();
            }
        }
        else
        {
            PlayerDie();
        }
        

    }

    private void PlayerDie()
    {
        PlayAudio(fallAudio);
        OnGameOver();
    }

    private void AddScore()
    {
        Vector3 hitPos=transform.position;
        hitPos.y = _currentStage.transform.position.y; 
        float targetDistan=Vector3.Distance(hitPos,_currentStage.transform.position);
        if (targetDistan < 0.1f)
        {
            _lastScore *= 2;
        }
        else
        {
            _lastScore = 1;
        }
        score+=_lastScore;
        scoreText.text="sorce"+score.ToString();
    }

    private void MoveCamera()
    {
        Camera.main.transform.DOMove(transform.position + _cameraRelativePosition, 1);
        
    }

    private void OnGameOver()
    {
        _enableInput = false;
        finalScoreText.text="final sorce"+score.ToString();
        restartButton.gameObject.SetActive(true);
        finalScoreText.gameObject.SetActive(true);
        gameOver.SetActive(true);
        canvas.gameObject.SetActive(true);
        canvas.GetComponentInChildren<Image>().color = new Color(1,1,1,0.5f);
    }

    private void PlayAudio(AudioClip audioClip)
    {
        audioSource.clip=audioClip;
        audioSource.Play();
    }
}
