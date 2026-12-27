using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;

/// <summary>
/// Class used to hold the output of a query of all effects currently active on a Permanent to allow checking all effects for a permanent faster than iterating over effects multiple separate times.
/// Currently only checks the HasX effects. Can be expanded with any other effects we would want to check for in short order for visual display
/// RetaliationCount and AllianceCount could be captured on this class
/// Purposefully did not include tracking Sec Attack changes or Link Max changes as those do specific math and I don't want to overcomplicate this class further just yet
/// It's own object so additional check functionality can be added without major rework
/// </summary>
public class PermanentEffectRecord
{
    public PermanentEffects PermanentEffects { get; set; } = PermanentEffects.None;

    #region Hashtables for checks for the related Permanent
    private Hashtable OnPlayHashtable { get; set; }
    private Hashtable WhenDigivolvingHashtable { get; set; }
    private Hashtable WhenAttackingHashtable { get; set; }
    private Hashtable OnDeletionHashtable { get; set; }
    private Hashtable PierceHashtable { get; set; }
    private Hashtable WouldBeDeletedNotBattleHashtable { get; set; }
    private Hashtable WouldBeDeletedInBattleHashtable {get; set; }
    #endregion

    /// <summary>
    /// Function to get a record of all active effects for the permanent in one go to then display without checking each HasX method individually
    /// </summary>
    /// <param name="permanent">The permanent to query</param>
    /// <param name="checkEffects">Flag of which effects to check for, used for short circuiting. If you only need to know if it has a specific 2, this can be used to short circuit and not waste time checking the others</param>
    /// <returns>PermanentEffectRecord representing the checked information for the Permanent that can then be used all at once for displaying multiple markers</returns>
    public static PermanentEffectRecord GetPermanentEffects(Permanent thisPermanent, PermanentEffects checkEffects = PermanentEffects.All)
    {
        PermanentEffectRecord result = new();
        PermanentEffects currentToCheck;

        #region EffectTiming.None
        currentToCheck = checkEffects & PermanentEffects.NoneTiming;
        if (currentToCheck != 0)
        {
            #region if attacking digimon has collision for blocker specifically
            if (checkEffects.CheckFlags(PermanentEffects.Blocker)
                && GManager.instance.attackProcess.ActiveAttack()
                && CardEffectCommons.IsPermanentExistsOnBattleArea(thisPermanent))
            {
                Permanent attackingPermanent = GManager.instance.attackProcess.AttackingPermanent;

                if (attackingPermanent != null
                    && attackingPermanent.TopCard != null
                    && attackingPermanent.TopCard.Owner != thisPermanent.TopCard.Owner
                    && attackingPermanent.HasCollision)
                {
                    ActivateClass fakeCollisionClass = new();
                    fakeCollisionClass.SetUpICardEffect("Collision", _ => true, attackingPermanent.TopCard);
                    fakeCollisionClass.SetIsDigimonEffect(true);

                    if (!thisPermanent.TopCard.CanNotBeAffected(fakeCollisionClass))//Check can be affected by opponent's Digimon effects
                        result.PermanentEffects |= PermanentEffects.Blocker;
                }
            }
            #endregion

            bool needToCheckCollision = checkEffects.CheckFlags(PermanentEffects.Collision);

            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                //Player Effects
                foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.None))
                {
                    result = NoneEffects(thisPermanent, checkEffects, result, cardEffect, needToCheckCollision);
                    if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_NONE;
                }
                
                //Security Effects
                foreach (CardSource cardSource in player.SecurityCards)
                {
                    if (cardSource.IsFlipped)
                        continue;

                    foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.None))
                    {
                        result = NoneEffects(thisPermanent, checkEffects, result, cardEffect, needToCheckCollision);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_NONE;
                    }
                }

                //Permanent Effects
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.None))
                    {
                        result = NoneEffects(thisPermanent, checkEffects, result, cardEffect, needToCheckCollision);
                        if (permanent == thisPermanent)//Unblockable and any future effects which can only be for themselves with no CanTrigger to check who it applies to
                        {
                            result = SelfNoneEffects(thisPermanent, checkEffects, result, cardEffect);
                        }
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_NONE;
                    }
                }
            }
        }
        #endregion

        AFTER_NONE:;

        #region EffectTiming.OnDetermineDoSecurityCheck
        currentToCheck = checkEffects & PermanentEffects.OnDetermineDoSecurityCheckTiming;
        if (currentToCheck != 0)
        {
            result.PierceHashtable = CardEffectCommons.PierceCheckHashtableOfPermanent(thisPermanent);

            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                //Player Effects
                foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.OnDetermineDoSecurityCheck))
                {
                    result = OnDetermineDoSecurityCheckEffects(thisPermanent, checkEffects, result, cardEffect);
                    if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_SECURITY_CHECK;
                }
                
                //Security Effects
                foreach (CardSource cardSource in player.SecurityCards)
                {
                    if (cardSource.IsFlipped)
                        continue;

                    foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.OnDetermineDoSecurityCheck))
                    {
                        result = OnDetermineDoSecurityCheckEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_SECURITY_CHECK;
                    }
                }

                //Permanent Effects
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.OnDetermineDoSecurityCheck))
                    {
                        result = OnDetermineDoSecurityCheckEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_SECURITY_CHECK;
                    }
                }
            }
        }
        #endregion

        AFTER_SECURITY_CHECK:;

        #region EffectTiming.OnAllyAttack
        currentToCheck = checkEffects & PermanentEffects.OnAllyAttackTiming;
        if (currentToCheck != 0)
        {
            result.WhenAttackingHashtable = new Hashtable()
            {
                {"AttackingPermanent", thisPermanent}
            };

            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                //Player Effects
                foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.OnAllyAttack))
                {
                    result = OnAllyAttackEffects(thisPermanent, checkEffects, result, cardEffect);
                    if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_ATTACK;
                }
                
                //Security Effects
                foreach (CardSource cardSource in player.SecurityCards)
                {
                    if (cardSource.IsFlipped)
                        continue;

                    foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.OnAllyAttack))
                    {
                        result = OnAllyAttackEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_ATTACK;
                    }
                }

                //Permanent Effects
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.OnAllyAttack))
                    {
                        if (permanent == thisPermanent)//Raid and any future effects which can only be for themselves with no CanTrigger to check who it applies to
                        {
                            result = SelfOnAllyAttackEffects(thisPermanent, checkEffects, result, cardEffect);
                        }
                        result = OnAllyAttackEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_ATTACK;
                    }
                }
            }
        }
        #endregion

        AFTER_ON_ATTACK:;
    
        #region EffectTiming.OnDestroyedAnyone
        currentToCheck = checkEffects & PermanentEffects.OnDestroyedAnyoneTiming;
        if (currentToCheck != 0)
        {
            result.OnDeletionHashtable = CardEffectCommons.OnDeletionCheckHashtableOfPermanent(thisPermanent);
            
            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                //Player Effects
                foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.OnDestroyedAnyone))
                {
                    result = OnDestroyedAnyoneEffects(thisPermanent, checkEffects, result, cardEffect);
                    if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_DESTROYED;
                }
                
                //Security Effects
                foreach (CardSource cardSource in player.SecurityCards)
                {
                    if (cardSource.IsFlipped)
                        continue;

                    foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.OnDestroyedAnyone))
                    {
                        result = OnDestroyedAnyoneEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_DESTROYED;
                    }
                }

                //Permanent Effects
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.OnDestroyedAnyone))
                    {
                        result = OnDestroyedAnyoneEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_DESTROYED;
                    }
                }
            }
        }
        #endregion

        AFTER_ON_DESTROYED:;
    
        #region EffectTiming.WhenRemoveField
        currentToCheck = checkEffects & PermanentEffects.WhenRemoveFieldTiming;
        if(currentToCheck != 0)
        {
            //The current only effect in this category is guard, it cannot ever be given by another permanent, security or player and must be granted via AddSkillEffect
            //so only check the one Permanent
            foreach (ICardEffect cardEffect in thisPermanent.EffectList(EffectTiming.WhenRemoveField))
            {
                result = WhenRemoveFieldsEffects(thisPermanent, checkEffects, result, cardEffect);
                if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_WHEN_REMOVE_FIELD;
            }
        }
        #endregion

        AFTER_WHEN_REMOVE_FIELD:;
    
        #region EffectTiming.OnEndTurn
        currentToCheck = checkEffects & PermanentEffects.OnEndTurnTiming;
        if(currentToCheck != 0)
        {
            //All current effects in this category cannot ever be given by another permanent, security or player and must be granted via AddSkillEffect
            //so only check the one Permanent
            foreach (ICardEffect cardEffect in thisPermanent.EffectList(EffectTiming.OnEndTurn))
            {
                result = OnEndTurnEffects(thisPermanent, checkEffects, result, cardEffect);
                if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_TURN_END;
            }
        }
        #endregion

        AFTER_TURN_END:;

        #region EffectTiming.OnEnterFieldAnyone
        currentToCheck = checkEffects & PermanentEffects.OnEnterFieldAnyoneTiming;
        if(currentToCheck != 0)
        {
            result.WhenDigivolvingHashtable = CardEffectCommons.WhenDigivolutionCheckHashtableOfPermanent(thisPermanent);
            result.OnPlayHashtable = CardEffectCommons.OnPlayCheckHashtableOfPermanent(thisPermanent);

            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                //Player Effects
                foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.OnEnterFieldAnyone))
                {
                    result = OnEnterFieldAnyoneEffects(thisPermanent, checkEffects, result, cardEffect);
                    if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_ENTER_FIELD;
                }
                
                //Security Effects
                foreach (CardSource cardSource in player.SecurityCards)
                {
                    if (cardSource.IsFlipped)
                        continue;

                    foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.OnEnterFieldAnyone))
                    {
                        result = OnEnterFieldAnyoneEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_ENTER_FIELD;
                    }
                }

                //Permanent Effects
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.OnEnterFieldAnyone))
                    {
                        result = OnEnterFieldAnyoneEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_ENTER_FIELD;
                    }
                }
            }
        }
        #endregion

        AFTER_ON_ENTER_FIELD:;
    
        #region EffectTiming.WhenPermanentWouldBeDeleted
        currentToCheck = checkEffects & PermanentEffects.WhenPermanentWouldBeDeletedTiming;
        if(currentToCheck != 0)
        {
            result.WouldBeDeletedNotBattleHashtable = new Hashtable()
                {
                    {"Permanents", new List<Permanent>() { thisPermanent }}
                };
            result.WouldBeDeletedInBattleHashtable = new Hashtable
                {
                    { "Permanents", new List<Permanent>() { thisPermanent } },
                    { "battle", new IBattle(null, null, null) }
                };
                
            //All current effects in this category cannot ever be given by another permanent, security or player and must be granted via AddSkillEffect
            //so only check the one Permanent
            foreach (ICardEffect cardEffect in thisPermanent.EffectList(EffectTiming.WhenPermanentWouldBeDeleted))
            {
                result = WhenPermanentWouldBeDeletedEffects(thisPermanent, checkEffects, result, cardEffect);
                if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_WHEN_WOULD_DELETE;
            }
        }
        #endregion

        AFTER_WHEN_WOULD_DELETE:;

        #region EffectTiming.OnDeclaration
        currentToCheck = checkEffects & PermanentEffects.OnDeclarationTiming;
        if(currentToCheck != 0)
        {
            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                //Player Effects
                foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.OnDeclaration))
                {
                    result = OnDeclarationEffects(thisPermanent, checkEffects, result, cardEffect);
                    if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_DECLARATION;
                }
                
                //Security Effects
                foreach (CardSource cardSource in player.SecurityCards)
                {
                    if (cardSource.IsFlipped)
                        continue;

                    foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.OnDeclaration))
                    {
                        result = OnDeclarationEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_DECLARATION;
                    }
                }

                //Permanent Effects
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.OnDeclaration))
                    {
                        result = OnDeclarationEffects(thisPermanent, checkEffects, result, cardEffect);
                        if (result.PermanentEffects.CheckFlags(currentToCheck)) goto AFTER_ON_DECLARATION;
                    }
                }
            }
        }
        #endregion

        AFTER_ON_DECLARATION:;

        return result;
    }


    // TODO: trying out on PermanentDetails with above method first, implement this for showing icons like blocker icon or new iceclad icon once above is proven. 
    // Did EffectTiming.None already as Blocker and Collision have a unique interaction, and as example of structure. The rest will just use the equivalent private effects methods
    /// <summary>
    /// Function to get a map of records of active effects for all permanents, attempting to get the entire field. Used for display set up in TurnStateMachine
    /// </summary>
    /// <param name="checkEffects">Flag of which effects to check for. If you only need to know if it has a specific 2, this can be used to not waste time checking the others</param>
    /// <returns>Map of Permanent to the rrecord of active effects for that permanent based on what was checked here</returns>
    // public static Dictionary<Permanent, PermanentEffectRecord> GetAllPermanentEffects(PermanentEffects checkEffects = PermanentEffects.All)
    // {
    //     Dictionary<Permanent, PermanentEffectRecord> resultsMap = GManager.instance.turnStateMachine.gameContext.Players
    //                 .Map(player => player.GetFieldPermanents())
    //                 .Flat()
    //                 .Select((permanent) => new {Key = permanent, Value = new PermanentEffectRecord()})
    //                 .ToDictionary(item => item.Key, item => item.Value);

    //     PermanentEffects currentToCheck;

    //     #region EffectTiming.None
    //     currentToCheck = checkEffects & PermanentEffects.NoneTiming;
    //     if (currentToCheck != 0)
    //     {
    //         bool isAttack = checkEffects.CheckFlags(PermanentEffects.Blocker) && GManager.instance.attackProcess.ActiveAttack();
    //         bool needToCheckCollision = isAttack || checkEffects.CheckFlags(PermanentEffects.Collision);
    //         foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
    //         {
    //             //Player Effects
    //             foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.None))
    //             {
    //                 foreach (Permanent thisPermanent in resultsMap.Keys)
    //                 {
    //                     if (resultsMap[thisPermanent].PermanentEffects.CheckFlags(currentToCheck)) continue;
    //                     resultsMap[thisPermanent] = NoneEffects(thisPermanent, checkEffects, resultsMap[thisPermanent], cardEffect, needToCheckCollision);
    //                 }
    //             }
                
    //             //Security Effects
    //             foreach (CardSource cardSource in player.SecurityCards)
    //             {
    //                 if (cardSource.IsFlipped)
    //                     continue;

    //                 foreach (ICardEffect cardEffect in cardSource.EffectList(EffectTiming.None))
    //                 {
    //                     foreach (Permanent thisPermanent in resultsMap.Keys)
    //                     {
    //                         if (resultsMap[thisPermanent].PermanentEffects.CheckFlags(currentToCheck)) continue;
    //                         resultsMap[thisPermanent] = NoneEffects(thisPermanent, checkEffects, resultsMap[thisPermanent], cardEffect, needToCheckCollision);
    //                     }
    //                 }
    //             }

    //             //Permanent Effects
    //             foreach (Permanent permanent in player.GetFieldPermanents())
    //             {
    //                 foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.None))
    //                 {
    //                     foreach (Permanent thisPermanent in resultsMap.Keys)
    //                     {
    //                         if (resultsMap[thisPermanent].PermanentEffects.CheckFlags(currentToCheck)) continue;
    //                         resultsMap[thisPermanent] = NoneEffects(thisPermanent, checkEffects, resultsMap[thisPermanent], cardEffect, needToCheckCollision);
    //                     }
    //                 }
    //             }
    //         }

    //         #region if attacking digimon has collision for blocker specifically, makign use of having already had the chance to capture all instances of collision
    //         if (isAttack)
    //         {
    //             Permanent attackingPermanent = GManager.instance.attackProcess.AttackingPermanent;

    //             if (attackingPermanent != null
    //                 && attackingPermanent.TopCard != null
    //                 && resultsMap[attackingPermanent].PermanentEffects.CheckFlags(PermanentEffects.Collision)
    //                 )
    //             {
    //                 ActivateClass fakeCollisionClass = new();
    //                 fakeCollisionClass.SetUpICardEffect("Collision", _ => true, attackingPermanent.TopCard);
    //                 fakeCollisionClass.SetIsDigimonEffect(true);

    //                 foreach(Permanent thisPermanent in attackingPermanent.TopCard.Owner.Enemy.GetBattleAreaDigimons())
    //                 {
    //                     if (!thisPermanent.TopCard.CanNotBeAffected(fakeCollisionClass))//Check can be affected by opponent's Digimon effects
    //                         resultsMap[attackingPermanent].PermanentEffects |= PermanentEffects.Blocker;
    //                 }
    //             }
    //         }
    //         #endregion
    //     }
    //     #endregion

    //     return resultsMap;
    // }

    private static PermanentEffectRecord NoneEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect, bool needToCheckCollision)
    {
        if (checkEffects.CheckFlags(PermanentEffects.Blocker) && cardEffect is IBlockerEffect)
        {
            if (cardEffect.CanTrigger(null))
            {
                if (((IBlockerEffect)cardEffect).IsBlocker(thisPermanent))
                {
                    result.PermanentEffects |= PermanentEffects.Blocker;
                }
            }
        }

        if (checkEffects.CheckFlags(PermanentEffects.Jamming) && cardEffect is ICanNotBeDestroyedByBattleEffect)
        {
            if (cardEffect.EffectName == "Jamming" && cardEffect.CanTrigger(null))
            {
                if (((ICanNotBeDestroyedByBattleEffect)cardEffect).PermanentCondition(thisPermanent))
                {
                    result.PermanentEffects |= PermanentEffects.Jamming;
                }
            }
        }
        
        if (checkEffects.CheckFlags(PermanentEffects.Iceclad) && cardEffect is IIcecladEffect)
        {
            if (cardEffect.CanTrigger(null))
            {
                if (((IIcecladEffect)cardEffect).HasIceclad(thisPermanent))
                {
                    result.PermanentEffects |= PermanentEffects.Iceclad;
                }
            }
        }

        if (checkEffects.CheckFlags(PermanentEffects.Reboot) && cardEffect is IRebootEffect)
        {
            if (cardEffect.CanTrigger(null))
            {
                if (((IRebootEffect)cardEffect).HasReboot(thisPermanent))
                {
                    result.PermanentEffects |= PermanentEffects.Reboot;
                }
            }
        }

        if (checkEffects.CheckFlags(PermanentEffects.Rush) && cardEffect is IRushEffect)
        {
            if (cardEffect.CanTrigger(null))
            {
                if (((IRushEffect)cardEffect).HasRush(thisPermanent))
                {
                    result.PermanentEffects |= PermanentEffects.Rush;
                }
            }
        }

        if (needToCheckCollision && cardEffect is ICollisionEffect)
        {
            if (cardEffect.CanTrigger(null))
            {
                if (((ICollisionEffect)cardEffect).HasCollision(thisPermanent))
                {
                    result.PermanentEffects |= PermanentEffects.Collision;
                }
            }
        }

        return result;
    }

    //Method for effects that can only come from the permanent itself, to be called separately when ThisPermanent = current Permanent
    private static PermanentEffectRecord SelfNoneEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is CannotBlockClass cannotBlockClass && cardEffect.EffectName == "Unblockable")//No CanTrigger check, so faster to just assign than to CheckFlags
        {
            result.PermanentEffects |= PermanentEffects.Unblockable;
        }

        return result;
    }

    private static PermanentEffectRecord OnDetermineDoSecurityCheckEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (checkEffects.CheckFlags(PermanentEffects.Piercing) && cardEffect is ActivateICardEffect
            && (cardEffect.EffectName == "Pierce" || cardEffect.EffectName == "Piercing"))
        {
            if (cardEffect.CanTrigger(result.PierceHashtable))
            {
                result.PermanentEffects |= PermanentEffects.Piercing;
            }
        }

        return result;
    }

    private static PermanentEffectRecord OnAllyAttackEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Alliance) && cardEffect.EffectName == "Alliance")
            {
                if (cardEffect.CanTrigger(result.WhenAttackingHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Alliance;
                }
            }
        }

        return result;
    }

    private static PermanentEffectRecord SelfOnAllyAttackEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Raid) && cardEffect.EffectName == "Raid")
            {
                if (cardEffect.CanTrigger(result.WhenAttackingHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Raid;
                }
            }
        }

        return result;
    }

    private static PermanentEffectRecord OnDestroyedAnyoneEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Retaliation) && cardEffect.EffectName == "Retaliation")
            {
                if (cardEffect.CanTrigger(result.OnDeletionHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Retaliation;
                }
            }

            if (checkEffects.CheckFlags(PermanentEffects.Ascension) && cardEffect.EffectName == "Ascension")
            {
                if (cardEffect.CanTrigger(result.OnDeletionHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Ascension;
                }
            }

            if (checkEffects.CheckFlags(PermanentEffects.Fortitude) && cardEffect.EffectName == "Fortitude")
            {
                if (cardEffect.CanTrigger(result.OnDeletionHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Fortitude;
                }
            }
        }

        return result;
    }

    private static PermanentEffectRecord WhenRemoveFieldsEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (cardEffect.EffectName == "Guard")//No CanTrigger check, so faster to just assign than to CheckFlags
            {
                result.PermanentEffects |= PermanentEffects.Guard;
            }
        }

        return result;
    }

    private static PermanentEffectRecord OnEndTurnEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Engage) && cardEffect.EffectName == "Engage")
            {
                if (cardEffect.CanTrigger(null))
                {
                    result.PermanentEffects |= PermanentEffects.Engage;
                }
            }

            if (checkEffects.CheckFlags(PermanentEffects.Vortex) && cardEffect.EffectName == "Vortex")
            {
                if (cardEffect.CanTrigger(null))
                {
                    result.PermanentEffects |= PermanentEffects.Vortex;
                }
            }
        }

        return result;
    }

    private static PermanentEffectRecord OnEnterFieldAnyoneEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Blitz) &&
                (cardEffect.CanTrigger(result.WhenDigivolvingHashtable) || cardEffect.CanTrigger(result.OnPlayHashtable)))
            {
                if (!string.IsNullOrEmpty(cardEffect.EffectDiscription))
                {
                    if (cardEffect.EffectDiscription.Contains("Blitz"))
                    {
                        result.PermanentEffects |= PermanentEffects.Blitz;
                    }
                }
            }
        }

        return result;
    }

    private static PermanentEffectRecord WhenPermanentWouldBeDeletedEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Evade) && cardEffect.EffectName == "Evade")
            {
                if (cardEffect.CanTrigger(result.WouldBeDeletedNotBattleHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Evade;
                }
            }

            if (checkEffects.CheckFlags(PermanentEffects.Barrier) && cardEffect.EffectName == "Barrier")
            {
                if (cardEffect.CanTrigger(result.WouldBeDeletedInBattleHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.Barrier;
                }
            }

            if (cardEffect.EffectName == "Partition")//No CanTrigger check, so faster to just assign than to CheckFlags
            {
                result.PermanentEffects |= PermanentEffects.Partition;
            }

            if (cardEffect.EffectName == "<Scapegoat>")//No CanTrigger check, so faster to just assign than to CheckFlags
            {
                result.PermanentEffects |= PermanentEffects.Scapegoat;
            }

            if (cardEffect.EffectName == "Decoy")//No CanTrigger check, so faster to just assign than to CheckFlags
            {
                result.PermanentEffects |= PermanentEffects.Decoy;
            }

            if (cardEffect.EffectName == "Armor Purge")
            {
                if (cardEffect.CanTrigger(result.WouldBeDeletedNotBattleHashtable))
                {
                    result.PermanentEffects |= PermanentEffects.ArmorPurge;
                }
            }

        }

        return result;
    }

    private static PermanentEffectRecord OnDeclarationEffects(Permanent thisPermanent, PermanentEffects checkEffects, PermanentEffectRecord result, ICardEffect cardEffect)
    {
        if (cardEffect is ActivateICardEffect)
        {
            if (checkEffects.CheckFlags(PermanentEffects.Mindlink) && !String.IsNullOrEmpty(cardEffect.EffectDiscription) && cardEffect.EffectDiscription.Contains("Mind Link"))
            {
                if (cardEffect.CanTrigger(null))
                {
                    result.PermanentEffects |= PermanentEffects.Mindlink;
                }
            }
        }

        return result;
    }
}

[Flags]
public enum PermanentEffects : uint
{
    None = 0,
    Blocker = 1,
    Jamming = 2,
    Iceclad = 4,
    Piercing = 8,
    Reboot = 16,
    Raid = 32,
    Rush = 64,
    Retaliation = 128,
    Ascension = 256,
    Guard = 512,
    Engage = 1024,
    Fortitude = 2048,
    Blitz = 4096,
    Evade = 8192,
    Mindlink = 16384,
    Barrier = 32768,
    Alliance = 65536,
    Collision = 131072,
    Partition = 262144,
    Scapegoat = 524288,
    Vortex = 1048576,
    Unblockable = 2097152,
    Decoy = 4194304,
    ArmorPurge = 8388608,

    //Combinations used in the checker function logic. Be sure to update if any more are added above
    NoneTiming = Blocker | Jamming | Iceclad | Reboot | Rush | Collision | Unblockable,
    OnDetermineDoSecurityCheckTiming = Piercing,
    OnAllyAttackTiming = Raid | Alliance,
    OnDestroyedAnyoneTiming = Retaliation | Ascension | Fortitude,
    WhenRemoveFieldTiming = Guard,
    OnEndTurnTiming = Engage | Vortex,
    OnEnterFieldAnyoneTiming = Blitz,
    WhenPermanentWouldBeDeletedTiming = Evade | Barrier | Partition | Scapegoat | Decoy | ArmorPurge,
    OnDeclarationTiming = Mindlink,
    All = ArmorPurge * 2 - 1//Highest * 2 - 1 is all currently used bits. Change the used value here if any more are added
}

public static class PermanentEffectFunctions
{
    public static bool CheckFlags(this PermanentEffects actual, PermanentEffects expected)
    {
        return (expected & actual) == expected;
    }
    
    public static bool HasAnyFlag(this PermanentEffects actual, params PermanentEffects[] flags)
    {
        PermanentEffects toCheck = PermanentEffects.None;
        foreach (PermanentEffects expected in flags)
            toCheck |= expected;
        return (toCheck & actual) != 0;
    }
}