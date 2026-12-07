using UnityEngine;

// Enemigo Muerto
public class S9_EMuertoState : S9_IEnemyState
{
    private readonly S9_EnemigoCilindro enemy;
    private readonly S9_EnemyStateMachine esm;

    // constructor necesita la clase ligada al GameObject que esta en la escena. (S9_EnemigoCilindro)
    public S9_EMuertoState(S9_EnemigoCilindro enemy, S9_EnemyStateMachine esm)
    {
        this.enemy = enemy;
        this.esm = esm;
    }

    // empieza el estado de muerto
    public void Enter()
    {
        Debug.Log("Estado: Bien Muerto");

        // Solo se puede morir una vez
        // la animacion ZombieDeath ya lo tira al suelo: el sprite no se rota ni se mueve
        if (enemy.muerto == false)
        {
            enemy.muerto = true;
            enemy.AnimarMuerte();       // se reproduce una vez y queda el cadaver quieto
            enemy.DesactivarFisica();   // sin collider ni rigidbody: solo queda el sprite en el suelo
        }
    }

    // Un zombie muerto no hace nada
    public void Execute()
    {
        return;
    }

    public void Exit()
    {
        return;
    }

    public void DibujarGizmos()
    {
        return;
    }
}
