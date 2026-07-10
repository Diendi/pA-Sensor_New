/*
 * mm_usart.h
 *
 *  Created on: Aug 18, 2023
 *      Author: Musil
 *
 *      contains my own USART functions and IRQ handler which allows for communication using a specified EOL character,
 *      rather than the HAL given 'waiting until specified number of bytes received'
 *
 */
#include "main.h"
#include "usart.h"

HAL_StatusTypeDef MM_HAL_UART_Receive_IT(UART_HandleTypeDef *huart, uint8_t *pData, uint16_t Size, uint8_t eol);
void MM_UART_IRQHandler(UART_HandleTypeDef *huart);
HAL_StatusTypeDef MM_UART_Receive_IT(UART_HandleTypeDef *huart);
static void UART_DMAAbortOnError(DMA_HandleTypeDef *hdma);
static void UART_EndRxTransfer(UART_HandleTypeDef *huart);
static HAL_StatusTypeDef UART_Transmit_IT(UART_HandleTypeDef *huart);
static HAL_StatusTypeDef UART_EndTransmit_IT(UART_HandleTypeDef *huart);
