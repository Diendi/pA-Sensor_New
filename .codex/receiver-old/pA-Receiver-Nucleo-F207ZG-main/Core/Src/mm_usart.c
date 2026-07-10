/*
 * mm_usart.c
 *
 *  Created on: Aug 18, 2023
 *      Author: Musil
 *
 *      contains my own USART functions and IRQ handler which allows for communication using a specified EOL character,
 *      rather than the HAL given 'waiting until specified number of bytes received'
 *
 */

#include "mm_usart.h"

//global eol character
uint8_t MM_USART_EOL;

/**
  * @brief Handle UART interrupt request. Modified f. EOL delimited Rx, needs to be called in corresponding ISR in ...xx_it.c file
  * @param huart UART handle.
  * @retval None
  */
void MM_UART_IRQHandler(UART_HandleTypeDef *huart)
{
	uint32_t isrflags   = READ_REG(huart->Instance->SR);
	  uint32_t cr1its     = READ_REG(huart->Instance->CR1);
	  uint32_t cr3its     = READ_REG(huart->Instance->CR3);
	  uint32_t errorflags = 0x00U;
	  uint32_t dmarequest = 0x00U;

	  /* If no error occurs */
	  errorflags = (isrflags & (uint32_t)(USART_SR_PE | USART_SR_FE | USART_SR_ORE | USART_SR_NE));
	  if (errorflags == RESET)
	  {
	    /* UART in mode Receiver -------------------------------------------------*/
	    if (((isrflags & USART_SR_RXNE) != RESET) && ((cr1its & USART_CR1_RXNEIE) != RESET))
	    {
	      MM_UART_Receive_IT(huart);
	      return;
	    }
	  }

	  /* If some errors occur */
	  if ((errorflags != RESET) && (((cr3its & USART_CR3_EIE) != RESET)
	                                || ((cr1its & (USART_CR1_RXNEIE | USART_CR1_PEIE)) != RESET)))
	  {
	    /* UART parity error interrupt occurred ----------------------------------*/
	    if (((isrflags & USART_SR_PE) != RESET) && ((cr1its & USART_CR1_PEIE) != RESET))
	    {
	      huart->ErrorCode |= HAL_UART_ERROR_PE;
	    }

	    /* UART noise error interrupt occurred -----------------------------------*/
	    if (((isrflags & USART_SR_NE) != RESET) && ((cr3its & USART_CR3_EIE) != RESET))
	    {
	      huart->ErrorCode |= HAL_UART_ERROR_NE;
	    }

	    /* UART frame error interrupt occurred -----------------------------------*/
	    if (((isrflags & USART_SR_FE) != RESET) && ((cr3its & USART_CR3_EIE) != RESET))
	    {
	      huart->ErrorCode |= HAL_UART_ERROR_FE;
	    }

	    /* UART Over-Run interrupt occurred --------------------------------------*/
	    if (((isrflags & USART_SR_ORE) != RESET) && (((cr1its & USART_CR1_RXNEIE) != RESET)
	                                                 || ((cr3its & USART_CR3_EIE) != RESET)))
	    {
	      huart->ErrorCode |= HAL_UART_ERROR_ORE;
	    }

	    /* Call UART Error Call back function if need be --------------------------*/
	    if (huart->ErrorCode != HAL_UART_ERROR_NONE)
	    {
	      /* UART in mode Receiver -----------------------------------------------*/
	      if (((isrflags & USART_SR_RXNE) != RESET) && ((cr1its & USART_CR1_RXNEIE) != RESET))
	      {
	        MM_UART_Receive_IT(huart);
	      }

	      /* If Overrun error occurs, or if any error occurs in DMA mode reception,
	         consider error as blocking */
	      dmarequest = HAL_IS_BIT_SET(huart->Instance->CR3, USART_CR3_DMAR);
	      if (((huart->ErrorCode & HAL_UART_ERROR_ORE) != RESET) || dmarequest)
	      {
	        /* Blocking error : transfer is aborted
	           Set the UART state ready to be able to start again the process,
	           Disable Rx Interrupts, and disable Rx DMA request, if ongoing */
	        UART_EndRxTransfer(huart);

	        /* Disable the UART DMA Rx request if enabled */
	        if (HAL_IS_BIT_SET(huart->Instance->CR3, USART_CR3_DMAR))
	        {
	          ATOMIC_CLEAR_BIT(huart->Instance->CR3, USART_CR3_DMAR);

	          /* Abort the UART DMA Rx stream */
	          if (huart->hdmarx != NULL)
	          {
	            /* Set the UART DMA Abort callback :
	               will lead to call HAL_UART_ErrorCallback() at end of DMA abort procedure */
	            huart->hdmarx->XferAbortCallback = UART_DMAAbortOnError;
	            if (HAL_DMA_Abort_IT(huart->hdmarx) != HAL_OK)
	            {
	              /* Call Directly XferAbortCallback function in case of error */
	              huart->hdmarx->XferAbortCallback(huart->hdmarx);
	            }
	          }
	          else
	          {
	            /* Call user error callback */
	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	            /*Call registered error callback*/
	            huart->ErrorCallback(huart);
	#else
	            /*Call legacy weak error callback*/
	            HAL_UART_ErrorCallback(huart);
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
	          }
	        }
	        else
	        {
	          /* Call user error callback */
	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	          /*Call registered error callback*/
	          huart->ErrorCallback(huart);
	#else
	          /*Call legacy weak error callback*/
	          HAL_UART_ErrorCallback(huart);
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
	        }
	      }
	      else
	      {
	        /* Non Blocking error : transfer could go on.
	           Error is notified to user through user error callback */
	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	        /*Call registered error callback*/
	        huart->ErrorCallback(huart);
	#else
	        /*Call legacy weak error callback*/
	        HAL_UART_ErrorCallback(huart);
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */

	        huart->ErrorCode = HAL_UART_ERROR_NONE;
	      }
	    }
	    return;
	  } /* End if some error occurs */

	  /* Check current reception Mode :
	     If Reception till IDLE event has been selected : */
	  if ((huart->ReceptionType == HAL_UART_RECEPTION_TOIDLE)
	      && ((isrflags & USART_SR_IDLE) != 0U)
	      && ((cr1its & USART_SR_IDLE) != 0U))
	  {
	    __HAL_UART_CLEAR_IDLEFLAG(huart);

	    /* Check if DMA mode is enabled in UART */
	    if (HAL_IS_BIT_SET(huart->Instance->CR3, USART_CR3_DMAR))
	    {
	      /* DMA mode enabled */
	      /* Check received length : If all expected data are received, do nothing,
	         (DMA cplt callback will be called).
	         Otherwise, if at least one data has already been received, IDLE event is to be notified to user */
	      uint16_t nb_remaining_rx_data = (uint16_t) __HAL_DMA_GET_COUNTER(huart->hdmarx);
	      if ((nb_remaining_rx_data > 0U)
	          && (nb_remaining_rx_data < huart->RxXferSize))
	      {
	        /* Reception is not complete */
	        huart->RxXferCount = nb_remaining_rx_data;

	        /* In Normal mode, end DMA xfer and HAL UART Rx process*/
	        if (huart->hdmarx->Init.Mode != DMA_CIRCULAR)
	        {
	          /* Disable PE and ERR (Frame error, noise error, overrun error) interrupts */
	          ATOMIC_CLEAR_BIT(huart->Instance->CR1, USART_CR1_PEIE);
	          ATOMIC_CLEAR_BIT(huart->Instance->CR3, USART_CR3_EIE);

	          /* Disable the DMA transfer for the receiver request by resetting the DMAR bit
	             in the UART CR3 register */
	          ATOMIC_CLEAR_BIT(huart->Instance->CR3, USART_CR3_DMAR);

	          /* At end of Rx process, restore huart->RxState to Ready */
	          huart->RxState = HAL_UART_STATE_READY;
	          huart->ReceptionType = HAL_UART_RECEPTION_STANDARD;

	          ATOMIC_CLEAR_BIT(huart->Instance->CR1, USART_CR1_IDLEIE);

	          /* Last bytes received, so no need as the abort is immediate */
	          (void)HAL_DMA_Abort(huart->hdmarx);
	        }

	        /* Initialize type of RxEvent that correspond to RxEvent callback execution;
	        In this case, Rx Event type is Idle Event */
	        huart->RxEventType = HAL_UART_RXEVENT_IDLE;

	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	        /*Call registered Rx Event callback*/
	        huart->RxEventCallback(huart, (huart->RxXferSize - huart->RxXferCount));
	#else
	        /*Call legacy weak Rx Event callback*/
	        HAL_UARTEx_RxEventCallback(huart, (huart->RxXferSize - huart->RxXferCount));
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
	      }
	      return;
	    }
	    else
	    {
	      /* DMA mode not enabled */
	      /* Check received length : If all expected data are received, do nothing.
	         Otherwise, if at least one data has already been received, IDLE event is to be notified to user */
	      uint16_t nb_rx_data = huart->RxXferSize - huart->RxXferCount;
	      if ((huart->RxXferCount > 0U)
	          && (nb_rx_data > 0U))
	      {
	        /* Disable the UART Parity Error Interrupt and RXNE interrupts */
	        ATOMIC_CLEAR_BIT(huart->Instance->CR1, (USART_CR1_RXNEIE | USART_CR1_PEIE));

	        /* Disable the UART Error Interrupt: (Frame error, noise error, overrun error) */
	        ATOMIC_CLEAR_BIT(huart->Instance->CR3, USART_CR3_EIE);

	        /* Rx process is completed, restore huart->RxState to Ready */
	        huart->RxState = HAL_UART_STATE_READY;
	        huart->ReceptionType = HAL_UART_RECEPTION_STANDARD;

	        ATOMIC_CLEAR_BIT(huart->Instance->CR1, USART_CR1_IDLEIE);

	        /* Initialize type of RxEvent that correspond to RxEvent callback execution;
	           In this case, Rx Event type is Idle Event */
	        huart->RxEventType = HAL_UART_RXEVENT_IDLE;

	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	        /*Call registered Rx complete callback*/
	        huart->RxEventCallback(huart, nb_rx_data);
	#else
	        /*Call legacy weak Rx Event callback*/
	        HAL_UARTEx_RxEventCallback(huart, nb_rx_data);
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
	      }
	      return;
	    }
	  }

	  /* UART in mode Transmitter ------------------------------------------------*/
	  if (((isrflags & USART_SR_TXE) != RESET) && ((cr1its & USART_CR1_TXEIE) != RESET))
	  {
	    UART_Transmit_IT(huart);
	    return;
	  }

	  /* UART in mode Transmitter end --------------------------------------------*/
	  if (((isrflags & USART_SR_TC) != RESET) && ((cr1its & USART_CR1_TCIE) != RESET))
	  {
	    UART_EndTransmit_IT(huart);
	    return;
	  }
	}



/**
  * @brief  Receive an amount of data in interrupt mode, Modified for EOL delimited continuous Rx
  * @note   Function is called under interruption only, once
  *         interruptions have been enabled by HAL_UART_Receive_IT()
  * @param  huart UART handle.
  * @retval HAL status
  */
HAL_StatusTypeDef MM_UART_Receive_IT(UART_HandleTypeDef *huart)
{
	uint8_t  *pdata8bits;
	  uint16_t *pdata16bits;

	  /* Check that a Rx process is ongoing */
	  if (huart->RxState == HAL_UART_STATE_BUSY_RX)
	  {
	    if ((huart->Init.WordLength == UART_WORDLENGTH_9B) && (huart->Init.Parity == UART_PARITY_NONE))
	    {
	      pdata8bits  = NULL;
	      pdata16bits = (uint16_t *) huart->pRxBuffPtr;
	      *pdata16bits = (uint16_t)(huart->Instance->DR & (uint16_t)0x01FF);
	      huart->pRxBuffPtr += 2U;
	    }
	    else
	    {
	      pdata8bits = (uint8_t *) huart->pRxBuffPtr;
	      pdata16bits  = NULL;

	      if ((huart->Init.WordLength == UART_WORDLENGTH_9B) || ((huart->Init.WordLength == UART_WORDLENGTH_8B) && (huart->Init.Parity == UART_PARITY_NONE)))
	      {
	        *pdata8bits = (uint8_t)(huart->Instance->DR & (uint8_t)0x00FF);
	      }
	      else
	      {
	        *pdata8bits = (uint8_t)(huart->Instance->DR & (uint8_t)0x007F);
	      }
	      huart->pRxBuffPtr += 1U;
	    }

	    //replace this part here by parsing for the EOL character '$'
	    if (*pdata8bits == MM_USART_EOL)
	    {

	      /* Disable the UART Data Register not empty Interrupt */
	      __HAL_UART_DISABLE_IT(huart, UART_IT_RXNE);

	      /* Disable the UART Parity Error Interrupt */
	      __HAL_UART_DISABLE_IT(huart, UART_IT_PE);

	      /* Disable the UART Error Interrupt: (Frame error, noise error, overrun error) */
	      __HAL_UART_DISABLE_IT(huart, UART_IT_ERR);

	      /* Rx process is completed, restore huart->RxState to Ready */
	      huart->RxState = HAL_UART_STATE_READY;

	      /* Initialize type of RxEvent to Transfer Complete */
	      huart->RxEventType = HAL_UART_RXEVENT_TC;

	      /* Check current reception Mode :
	         If Reception till IDLE event has been selected : */
	      if (huart->ReceptionType == HAL_UART_RECEPTION_TOIDLE)
	      {
	        /* Set reception type to Standard */
	        huart->ReceptionType = HAL_UART_RECEPTION_STANDARD;

	        /* Disable IDLE interrupt */
	        ATOMIC_CLEAR_BIT(huart->Instance->CR1, USART_CR1_IDLEIE);

	        /* Check if IDLE flag is set */
	        if (__HAL_UART_GET_FLAG(huart, UART_FLAG_IDLE))
	        {
	          /* Clear IDLE flag in ISR */
	          __HAL_UART_CLEAR_IDLEFLAG(huart);
	        }

	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	        /*Call registered Rx Event callback*/
	        huart->RxEventCallback(huart, huart->RxXferSize);
	#else
	        /*Call legacy weak Rx Event callback*/
	        HAL_UARTEx_RxEventCallback(huart, huart->RxXferSize);
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
	      }
	      else
	      {
	        /* Standard reception API called */
	#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
	        /*Call registered Rx complete callback*/
	        huart->RxCpltCallback(huart);
	#else
	        /*Call legacy weak Rx complete callback*/
	        HAL_UART_RxCpltCallback(huart);
	#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
	      }

	      return HAL_OK;
	    }
	    return HAL_OK;
	  }
	  else
	  {
	    return HAL_BUSY;
	  }
}

//redefined here, no changes, to clarify in main code that uart has been modified

/**
  * @brief  Receives an amount of data in non blocking mode.
  * @note   When UART parity is not enabled (PCE = 0), and Word Length is configured to 9 bits (M1-M0 = 01),
  *         the received data is handled as a set of u16. In this case, Size must indicate the number
  *         of u16 available through pData.
  * @param  huart Pointer to a UART_HandleTypeDef structure that contains
  *               the configuration information for the specified UART module.
  * @param  pData Pointer to data buffer (u8 or u16 data elements).
  * @param  Size  Amount of data elements (u8 or u16) to be received.
  * @param 	eol		End of Line character --> signals end of message
  * @retval HAL status
  */
HAL_StatusTypeDef MM_HAL_UART_Receive_IT(UART_HandleTypeDef *huart, uint8_t *pData, uint16_t Size, uint8_t eol)
{
	MM_USART_EOL = eol;
  /* Check that a Rx process is not already ongoing */
  if (huart->RxState == HAL_UART_STATE_READY)
  {
    if ((pData == NULL) || (Size == 0U))
    {
      return HAL_ERROR;
    }

    /* Set Reception type to Standard reception */
    huart->ReceptionType = HAL_UART_RECEPTION_STANDARD;

    return (UART_Start_Receive_IT(huart, pData, Size));
  }
  else
  {
    return HAL_BUSY;
  }
}

//defined in stm32f2xx_hal_uart.c but copied here because static and cannot use function from there

/**
  * @brief  DMA UART communication abort callback, when initiated by HAL services on Error
  *         (To be called at end of DMA Abort procedure following error occurrence).
  * @param  hdma  Pointer to a DMA_HandleTypeDef structure that contains
  *               the configuration information for the specified DMA module.
  * @retval None
  */
static void UART_DMAAbortOnError(DMA_HandleTypeDef *hdma)
{
  UART_HandleTypeDef *huart = (UART_HandleTypeDef *)((DMA_HandleTypeDef *)hdma)->Parent;
  huart->RxXferCount = 0x00U;
  huart->TxXferCount = 0x00U;

#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
  /*Call registered error callback*/
  huart->ErrorCallback(huart);
#else
  /*Call legacy weak error callback*/
  HAL_UART_ErrorCallback(huart);
#endif /* USE_HAL_UART_REGISTER_CALLBACKS */
}

/**
  * @brief  End ongoing Rx transfer on UART peripheral (following error detection or Reception completion).
  * @param  huart UART handle.
  * @retval None
  */
static void UART_EndRxTransfer(UART_HandleTypeDef *huart)
{
  /* Disable RXNE, PE and ERR (Frame error, noise error, overrun error) interrupts */
  ATOMIC_CLEAR_BIT(huart->Instance->CR1, (USART_CR1_RXNEIE | USART_CR1_PEIE));
  ATOMIC_CLEAR_BIT(huart->Instance->CR3, USART_CR3_EIE);

  /* In case of reception waiting for IDLE event, disable also the IDLE IE interrupt source */
  if (huart->ReceptionType == HAL_UART_RECEPTION_TOIDLE)
  {
    ATOMIC_CLEAR_BIT(huart->Instance->CR1, USART_CR1_IDLEIE);
  }

  /* At end of Rx process, restore huart->RxState to Ready */
  huart->RxState = HAL_UART_STATE_READY;
  huart->ReceptionType = HAL_UART_RECEPTION_STANDARD;
}

/**
  * @brief  Sends an amount of data in non blocking mode.
  * @param  huart  Pointer to a UART_HandleTypeDef structure that contains
  *                the configuration information for the specified UART module.
  * @retval HAL status
  */
static HAL_StatusTypeDef UART_Transmit_IT(UART_HandleTypeDef *huart)
{
  const uint16_t *tmp;

  /* Check that a Tx process is ongoing */
  if (huart->gState == HAL_UART_STATE_BUSY_TX)
  {
    if ((huart->Init.WordLength == UART_WORDLENGTH_9B) && (huart->Init.Parity == UART_PARITY_NONE))
    {
      tmp = (const uint16_t *) huart->pTxBuffPtr;
      huart->Instance->DR = (uint16_t)(*tmp & (uint16_t)0x01FF);
      huart->pTxBuffPtr += 2U;
    }
    else
    {
      huart->Instance->DR = (uint8_t)(*huart->pTxBuffPtr++ & (uint8_t)0x00FF);
    }

    if (--huart->TxXferCount == 0U)
    {
      /* Disable the UART Transmit Data Register Empty Interrupt */
      __HAL_UART_DISABLE_IT(huart, UART_IT_TXE);

      /* Enable the UART Transmit Complete Interrupt */
      __HAL_UART_ENABLE_IT(huart, UART_IT_TC);
    }
    return HAL_OK;
  }
  else
  {
    return HAL_BUSY;
  }
}

/**
  * @brief  Wraps up transmission in non blocking mode.
  * @param  huart  Pointer to a UART_HandleTypeDef structure that contains
  *                the configuration information for the specified UART module.
  * @retval HAL status
  */
static HAL_StatusTypeDef UART_EndTransmit_IT(UART_HandleTypeDef *huart)
{
  /* Disable the UART Transmit Complete Interrupt */
  __HAL_UART_DISABLE_IT(huart, UART_IT_TC);

  /* Tx process is ended, restore huart->gState to Ready */
  huart->gState = HAL_UART_STATE_READY;

#if (USE_HAL_UART_REGISTER_CALLBACKS == 1)
  /*Call registered Tx complete callback*/
  huart->TxCpltCallback(huart);
#else
  /*Call legacy weak Tx complete callback*/
  HAL_UART_TxCpltCallback(huart);
#endif /* USE_HAL_UART_REGISTER_CALLBACKS */

  return HAL_OK;
}

